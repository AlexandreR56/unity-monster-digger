using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Brototo.Gameplay;
using Brototo.Lighting;
using Brototo.Movement;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using MonsterDigger.Foundation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static MonsterDigger.Editor.ExplorationHudAuthoring;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    public static class LaboratoryAssemblyAuthoring
    {
        private const string Creatures = "Assets/MonsterDigger/Art/Creatures";
        private const string NativeFrame = "Prefabs_Component_Frames/";
        private const string NativeButtons = "Prefabs_Component_Buttons/";
        private const string NativeDemo = "Prefabs_Demo_UI/";
        private const string SnapMaterial = "Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Graphics/cfxr star ab.mat";
        private const string Jmo = "Assets/JMO Assets/Cartoon FX Remaster/";
        private static readonly Vector2 Middle = Vector2.one * .5f;
        private static readonly Vector2 TopLeft = Vector2.up;

        [MenuItem("Tools/Monster Digger/Install laboratory assembly")]
        public static void Install()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != CemeteryGroundAuthoring.ScenePath)
                throw new InvalidOperationException("Open Main in Edit Mode.");
            var roots = scene.GetRootGameObjects();
            var manager = roots.Single(root => root.name == "GameManager");
            var previous = manager.GetComponent<LaboratoryController>();
            var hud = manager.transform.Find("Exploration HUD").gameObject;
            var exploration = manager.GetComponent<GravediggerExploration>();
            var effects = manager.GetComponent<ExplorationEffects>();
            var economy = manager.GetComponent<EconomyState>();
            var pause = manager.GetComponent<BackgroundPause>();
            var player = roots.Single(root => root.name == "Gravedigger").GetComponent<PlayerMovement>();
            var view = roots.Single(root => root.name == "Main Camera").GetComponent<Camera>();
            var terrace = roots.Single(root => root.name == "Cemetery Layout").transform
                .Find("Sector 1 - Entrance and Laboratory/Laboratory Terrace");
            var laboratory = terrace.Find("Laboratory");
            var assemblyCamera = laboratory.Find("Assembly View").GetComponent<Camera>();
            if (previous != null)
            {
                using var previousState = new SerializedObject(previous);
                if (previousState.FindProperty("assemblyUI").objectReferenceValue != null)
                    return;
                Undo.DestroyObjectImmediate(previous);
                RemoveIncompleteBuild(manager.transform.Find("Laboratory Assembly HUD"));
                RemoveIncompleteBuild(laboratory.Find("Assembly Table Rig"));
            }
            var parts = AssetDatabase.FindAssets("t:BodyPartDefinition", new[] { Creatures })
                .Select(guid => Load<BodyPartDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .OrderBy(part => part.Family).ThenBy(part => part.Slot).ToArray();
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            try
            {
                ConfigureFinds(manager, exploration, parts);
                var controller = Undo.AddComponent<LaboratoryController>(manager);
                LaboratoryTable table = BuildTable(laboratory);
                FrameCamera(assemblyCamera, table);
                var ui = BuildUI(manager.transform, controller, exploration, economy, table);
                var revival = BuildRevival(laboratory, table);
                Set(controller, ("player", player), ("follow", view.GetComponent<PlayerCameraFollow>()),
                    ("view", view), ("assemblyView", assemblyCamera), ("entrance", terrace.Find("Laboratory Anchor")),
                    ("exploration", exploration), ("explorationEffects", effects), ("pause", pause),
                    ("canopy", laboratory.GetComponent<LaboratoryCanopy>()), ("explorationHud", hud),
                    ("assemblyUI", ui), ("table", table), ("revival", revival),
                    ("playerKey", player.transform.Find("Character key")?.GetComponent<Light>()));
                Selection.activeGameObject = manager;
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Could not save laboratory assembly in Main.");
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
            Debug.Log("[Monster Digger] Laboratory assembly installed with nine curated finds.");
        }

        [MenuItem("Tools/Monster Digger/Rebuild laboratory presentation")]
        public static void RebuildPresentation()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != CemeteryGroundAuthoring.ScenePath)
                throw new InvalidOperationException("Open Main in Edit Mode.");
            var manager = scene.GetRootGameObjects().Single(root => root.name == "GameManager");
            var controller = manager.GetComponent<LaboratoryController>();
            using var settings = new SerializedObject(controller);
            var old = (LaboratoryAssemblyUI)settings.FindProperty("assemblyUI").objectReferenceValue;
            var table = (LaboratoryTable)settings.FindProperty("table").objectReferenceValue;
            var framing = (Camera)settings.FindProperty("assemblyView").objectReferenceValue;
            var visuals = table.GetComponentInChildren<LaboratorySlotVisuals>(true);
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            try
            {
                var next = BuildUI(manager.transform, controller, manager.GetComponent<GravediggerExploration>(),
                    manager.GetComponent<EconomyState>(), table, visuals);
                settings.FindProperty("assemblyUI").objectReferenceValue = next;
                settings.FindProperty("revival").objectReferenceValue = BuildRevival(framing.transform.parent, table);
                var player = (PlayerMovement)settings.FindProperty("player").objectReferenceValue;
                settings.FindProperty("playerKey").objectReferenceValue = player.transform.Find("Character key")?.GetComponent<Light>();
                settings.ApplyModifiedProperties();
                Undo.DestroyObjectImmediate(old.gameObject);
                FrameCamera(framing, table);
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Could not save the laboratory presentation.");
                Undo.CollapseUndoOperations(group);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
        }

        private static void RemoveIncompleteBuild(Transform root)
        {
            if (root != null)
                Undo.DestroyObjectImmediate(root.gameObject);
        }

        private static void ConfigureFinds(GameObject manager, GravediggerExploration exploration, BodyPartDefinition[] parts)
        {
            var loot = new Dictionary<string, (string Family, AnatomicalSlot Slot)>
            {
                ["entry-path"] = ("Skeleton", AnatomicalSlot.Torso),
                ["crooked-tree"] = ("Skeleton", AnatomicalSlot.Head),
                ["first-tombs"] = ("Skeleton", AnatomicalSlot.LeftLeg),
                ["old-entrance"] = ("Skeleton", AnatomicalSlot.RightLeg),
                ["terrace-edge"] = ("Frankenstein", AnatomicalSlot.LeftArm),
                ["arena-path"] = ("Frankenstein", AnatomicalSlot.RightArm),
                ["east-enclosure"] = ("Skeleton", AnatomicalSlot.LeftArm),
                ["old-cemetery-path"] = ("Frankenstein", AnatomicalSlot.Head),
                ["necropolis-path"] = ("Frankenstein", AnatomicalSlot.Torso)
            };
            var sites = manager.GetComponentsInChildren<ExcavationSite>(true);
            foreach (var site in sites)
            {
                using var data = new SerializedObject(site);
                var key = data.FindProperty("siteId").stringValue;
                if (!loot.TryGetValue(key, out var rule))
                    continue;
                var part = parts.Single(candidate => candidate.Family == rule.Family && candidate.Slot == rule.Slot);
                data.FindProperty("anatomy").objectReferenceValue = part;
                data.ApplyModifiedProperties();
            }
            BindAnatomyCatalog(exploration, parts);
        }

        private static void BindAnatomyCatalog(GravediggerExploration exploration, BodyPartDefinition[] parts)
        {
            using var settings = new SerializedObject(exploration);
            ArrayField(settings.FindProperty("anatomyCatalog"), parts);
            settings.ApplyModifiedProperties();
        }

        internal static void InstallAdditionalFinds(BodyPartDefinition[] parts, string[] families)
        {
            Scene scene = SceneManager.GetSceneByPath(CemeteryGroundAuthoring.ScenePath);
            if (!scene.isLoaded)
                scene = EditorSceneManager.OpenScene(CemeteryGroundAuthoring.ScenePath, OpenSceneMode.Additive);
            var manager = scene.GetRootGameObjects().Single(root => root.name == "GameManager");
            var exploration = manager.GetComponent<GravediggerExploration>();
            using var settings = new SerializedObject(exploration);
            var sites = settings.FindProperty("sites");
            var installed = new Dictionary<string, ExcavationSite>(StringComparer.Ordinal);
            for (int i = 0; i < sites.arraySize; i++)
            {
                var existing = (ExcavationSite)sites.GetArrayElementAtIndex(i).objectReferenceValue;
                using var data = new SerializedObject(existing);
                installed.Add(data.FindProperty("siteId").stringValue, existing);
            }

            var positions = new[]
            {
                new[] { (-2.8f, -3.2f), (-4.2f, -6.5f), (-1f, -6f), (-3.9f, -9.1f), (-1.6f, -11f), (-4.9f, -11.9f) },
                new[] { (3.4f, -2.7f), (5.8f, -3.8f), (4.35f, -7.6f), (7.5f, -6.9f), (4.6f, -10.3f), (7.1f, -10.8f) },
                new[] { (10.4f, .8f), (12.2f, -2f), (12.8f, 3.4f), (9.5f, 5.7f), (12.1f, 6.7f), (9.5f, 9.3f) },
                new[] { (-8.6f, -.3f), (-6.2f, 1.7f), (-9.8f, 2.2f), (-10.9f, 5.2f), (-10.1f, 8.3f), (-7.8f, 10.1f) }
            };
            Physics.SyncTransforms();
            var occupied = installed.Values.Select(site => site.transform.position).ToList();
            var placements = new List<(BodyPartDefinition Part, string Id, Vector3 Position, ExcavationSite Previous)>();
            foreach (var part in parts.Where(part => families.Contains(part.Family)).OrderBy(part => part.DefinitionId, StringComparer.Ordinal))
            {
                string id = "anatomy-" + part.DefinitionId;
                if (installed.TryGetValue(id, out var existing))
                {
                    if (PrefabUtility.GetCorrespondingObjectFromSource(existing.gameObject) == null)
                        placements.Add((part, id, existing.transform.position, existing));
                    continue;
                }
                var (x, z) = positions[Array.IndexOf(families, part.Family)][(int)part.Slot];
                Vector3 position = ClearFindPosition(new Vector3(x, 0f, z), occupied);
                occupied.Add(position);
                placements.Add((part, id, position, null));
            }
            var bone = AnatomyFindPrefab(installed["entry-path"], "AnatomyFindBone");
            var skull = AnatomyFindPrefab(installed["crooked-tree"], "AnatomyFindSkull");
            var parent = installed["entry-path"].transform.parent;
            foreach (var (part, id, position, previous) in placements)
            {
                var template = part.Slot == AnatomicalSlot.Head ? skull : bone;
                var find = (GameObject)PrefabUtility.InstantiatePrefab(template, parent);
                Undo.RegisterCreatedObjectUndo(find, "Add anatomical excavation");
                find.name = id;
                find.transform.position = position;
                PrefabUtility.RecordPrefabInstancePropertyModifications(find);
                PrefabUtility.RecordPrefabInstancePropertyModifications(find.transform);
                var site = find.GetComponent<ExcavationSite>();
                using var binding = new SerializedObject(site);
                binding.FindProperty("siteId").stringValue = id;
                binding.FindProperty("anatomy").objectReferenceValue = part;
                binding.ApplyModifiedProperties();
                if (previous != null)
                    Undo.DestroyObjectImmediate(previous.gameObject);
                installed[id] = site;
            }
            var all = installed.Values.ToArray();
            ArrayField(sites, all);
            settings.ApplyModifiedProperties();
            BindAnatomyCatalog(exploration, parts.OrderBy(part => part.DefinitionId, StringComparer.Ordinal).ToArray());
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Unable to save the anatomy sites in Main.");
            Debug.Log($"[Monster Digger] {parts.Length} catalogue pieces, {all.Length} excavation sites.");
        }

        private static GameObject AnatomyFindPrefab(ExcavationSite source, string name)
        {
            string path = $"Assets/MonsterDigger/Art/Cemetery/Polish/{name}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
                return prefab;
            var template = Object.Instantiate(source.gameObject);
            try
            {
                template.name = name;
                template.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                using var binding = new SerializedObject(template.GetComponent<ExcavationSite>());
                binding.FindProperty("siteId").stringValue = "";
                binding.FindProperty("anatomy").objectReferenceValue = null;
                binding.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(template, path) ??
                    throw new IOException($"Unable to save {path}.");
            }
            finally { Object.DestroyImmediate(template); }
        }

        private static Vector3 ClearFindPosition(Vector3 center, IEnumerable<Vector3> occupied)
        {
            for (int ring = 0; ring <= 4; ring++)
            for (int direction = 0; direction < (ring == 0 ? 1 : 8); direction++)
            {
                float angle = direction * Mathf.PI * .25f;
                var point = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (ring * .44f);
                if (occupied.Any(site => (site - point).sqrMagnitude < 3.25f))
                    continue;
                if (Physics.OverlapSphere(point + Vector3.up * .32f, .75f, ~0, QueryTriggerInteraction.Ignore)
                    .Any(collider => collider is not TerrainCollider))
                    continue;
                return point;
            }
            throw new InvalidOperationException($"No clear excavation position near {center}.");
        }

        private static void FrameCamera(Camera view, LaboratoryTable table)
        {
            // Frame the actual table center and reserve the lower third for the inventory.
            Transform lab = view.transform.parent;
            Vector3 legs = (table.Target(4).position + table.Target(5).position) * .5f;
            Vector3 center = Vector3.Lerp(legs, table.Target(0).position, .48f);
            center += lab.right * .15f;
            Vector3 position = center - lab.forward * 2.85f + Vector3.up * 3.34f;
            Quaternion framing = Quaternion.LookRotation(center - position) * Quaternion.Euler(6.6f, 0f, 0f);
            Undo.RecordObjects(new Object[] { view, view.transform }, "Frame the assembly table");
            view.transform.SetPositionAndRotation(position, framing);
            view.fieldOfView = 45f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(view.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(view);
        }

        [MenuItem("Tools/Monster Digger/Apply laboratory polish V4")]
        private static void RefineInstalledPresentation()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != CemeteryGroundAuthoring.ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open Main in Edit Mode.");
            var manager = scene.GetRootGameObjects().Single(root => root.name == "GameManager");
            using var controller = new SerializedObject(manager.GetComponent<LaboratoryController>());
            var view = (Camera)controller.FindProperty("assemblyView").objectReferenceValue;
            var table = (LaboratoryTable)controller.FindProperty("table").objectReferenceValue;
            var hud = (LaboratoryAssemblyUI)controller.FindProperty("assemblyUI").objectReferenceValue;
            using var ui = new SerializedObject(hud);
            var tabs = ui.FindProperty("tabs");
            for (int i = 0; i < tabs.arraySize; i++)
            {
                var image = ((Button)tabs.GetArrayElementAtIndex(i).objectReferenceValue).transform.Find("Icon").GetComponent<Image>();
                var icon = image.rectTransform;
                Undo.RecordObject(icon, "Enlarge anatomy category");
                icon.sizeDelta = new Vector2(166f, 141f);
                icon.anchoredPosition = new Vector2(0f, 7f);
                Undo.RecordObject(image, "Keep anatomy illustrations distinct");
                image.sprite = CategoryIcon(i);
                PrefabUtility.RecordPrefabInstancePropertyModifications(icon);
                PrefabUtility.RecordPrefabInstancePropertyModifications(image);
            }
            var cards = ui.FindProperty("cards");
            for (int i = 0; i < cards.arraySize; i++)
            {
                var card = ((LaboratoryPartCard)cards.GetArrayElementAtIndex(i).objectReferenceValue).transform;
                using var fields = new SerializedObject(card.GetComponent<LaboratoryPartCard>());
                var count = (TMP_Text)fields.FindProperty("count").objectReferenceValue;
                var frame = card.Find("Carved anatomy frame").GetComponent<Image>();
                var icon = card.Find("Part illustration").GetComponent<Image>();
                Undo.RecordObjects(new Object[] { frame, icon.rectTransform, count, count.transform.parent }, "Refine the anatomy card");
                frame.color = new Color(.87f, .82f, .92f, .29f);
                icon.rectTransform.sizeDelta = Vector2.one * 189f;
                icon.rectTransform.anchoredPosition = new Vector2(0f, 9f);
                count.fontSizeMin = 30f;
                count.fontSizeMax = 53f;
                count.transform.parent.localScale = Vector3.one;
                PrefabUtility.RecordPrefabInstancePropertyModifications(count);
                PrefabUtility.RecordPrefabInstancePropertyModifications(count.transform.parent);
            }
            foreach (string name in new[] { "Power", "Speed", "Health" })
                StyleGauge((LaboratoryGauge)ui.FindProperty(name.ToLowerInvariant()).objectReferenceValue, name);

            FrameCamera(view, table);
            BuildRevival(view.transform.parent, table);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the laboratory polish.");
        }

        [MenuItem("Tools/Monster Digger/Apply laboratory polish V5")]
        private static void SimplifyInstalledInventory()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != CemeteryGroundAuthoring.ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open Main in Edit Mode.");
            var manager = scene.GetRootGameObjects().Single(root => root.name == "GameManager");
            var hud = manager.GetComponentInChildren<LaboratoryAssemblyUI>(true);
            using var ui = new SerializedObject(hud);
            var tabs = ui.FindProperty("tabs");
            var selections = ui.FindProperty("tabSelection");
            for (int i = 0; i < tabs.arraySize; i++)
                StyleCategory((Button)tabs.GetArrayElementAtIndex(i).objectReferenceValue,
                    (Image)selections.GetArrayElementAtIndex(i).objectReferenceValue, i);

            var cards = ui.FindProperty("cards");
            for (int i = 0; i < cards.arraySize; i++)
                StyleCard(((LaboratoryPartCard)cards.GetArrayElementAtIndex(i).objectReferenceValue).transform);

            foreach (string name in new[] { "power", "speed", "health" })
            {
                var gauge = (LaboratoryGauge)ui.FindProperty(name).objectReferenceValue;
                var row = (RectTransform)gauge.transform.Find(char.ToUpperInvariant(name[0]) + name.Substring(1) + " gauge");
                Undo.RecordObject(row, "Thicken statistic gauge");
                row.sizeDelta = new Vector2(row.sizeDelta.x, 52f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(row);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Unable to save laboratory inventory in Main.");
        }

        private static void StyleCategory(Button button, Image selection, int index)
        {
            var background = (Image)button.targetGraphic;
            var icon = button.transform.Find("Icon").GetComponent<Image>();
            RectTransform rect = icon.rectTransform;
            Undo.RecordObjects(new Object[] { background, selection, icon, rect }, "Simplify anatomy category");
            background.sprite = PaintedSprite("InventoryCell");
            background.color = new Color(.82f, .74f, .91f);
            selection.sprite = PaintedSprite("CategoryGold");
            selection.color = new Color(1f, .91f, .74f);
            icon.sprite = PaintedSprite(index switch
            {
                0 => "CategoryHead", 1 => "CategoryTorso", 2 => "CategoryArms", _ => "CategoryLegs"
            });
            rect.sizeDelta = new Vector2(157f, 104f);
            rect.anchoredPosition = new Vector2(0f, 1f);
            foreach (Object changed in new Object[] { background, selection, icon, rect })
                PrefabUtility.RecordPrefabInstancePropertyModifications(changed);
        }

        private static void StyleCard(Transform card)
        {
            Sprite sprite = PaintedSprite("InventoryCell");
            var nativeHitArea = card.GetComponent<Image>();
            var border = card.Find("Carved anatomy frame").GetComponent<Image>();
            var thumbnail = card.Find("Part illustration").GetComponent<Image>().rectTransform;
            Undo.RecordObjects(new Object[] { nativeHitArea, border, thumbnail, border.transform }, "Simplify inventory card");
            nativeHitArea.color = Color.clear;
            border.sprite = sprite;
            border.type = Image.Type.Sliced;
            border.color = new Color(.78f, .69f, .86f);
            border.transform.SetAsFirstSibling();
            thumbnail.sizeDelta = Vector2.one * 194f;
            thumbnail.anchoredPosition = new Vector2(0f, 7f);
            foreach (Object changed in new Object[] { nativeHitArea, border, thumbnail, border.transform })
                PrefabUtility.RecordPrefabInstancePropertyModifications(changed);
        }

        [MenuItem("Tools/Monster Digger/Frame assembly camera from table targets")]
        private static void Reframe()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != CemeteryGroundAuthoring.ScenePath)
                throw new InvalidOperationException("Open Main in Edit Mode.");
            var manager = scene.GetRootGameObjects().Single(root => root.name == "GameManager");
            using var lab = new SerializedObject(manager.GetComponent<LaboratoryController>());
            FrameCamera((Camera)lab.FindProperty("assemblyView").objectReferenceValue,
                (LaboratoryTable)lab.FindProperty("table").objectReferenceValue);
            EditorSceneManager.SaveScene(scene);
        }

        private static LaboratoryTable BuildTable(Transform laboratory)
        {
            var bed = laboratory.Find("Experiment Bed");
            var mesh = bed.GetComponentInChildren<MeshFilter>();
            Bounds bounds = mesh.GetComponent<Renderer>().bounds;
            Vector3 forward = laboratory.forward;
            Vector3 foot = bounds.center - forward * .64f;
            Vector3 head = bounds.center + forward * .58f;
            var sample = new GameObject("Bed Surface Probe");
            try
            {
                sample.transform.SetPositionAndRotation(mesh.transform.position, mesh.transform.rotation);
                sample.transform.localScale = mesh.transform.lossyScale;
                var collider = sample.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh.sharedMesh;
                Physics.SyncTransforms();
                foot.y = FindTableHeight(collider, foot, bounds.max.y);
                head.y = FindTableHeight(collider, head, bounds.max.y);
            }
            finally { Object.DestroyImmediate(sample); }

            var root = Node(laboratory, "Assembly Table Rig");
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Install the assembly preview");
            Vector3 bedDirection = (head - foot).normalized;
            Vector3 normal = Vector3.Cross(bedDirection, laboratory.right).normalized;
            root.SetPositionAndRotation(foot + normal * .095f, Quaternion.LookRotation(normal, bedDirection));
            var rig = ((GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>($"{Creatures}/MonsterDiggerRig.prefab"), root))
                .GetComponent<MonsterRigBinder>();
            rig.transform.localScale = Vector3.one * 1.20f;
            var animator = rig.GetComponent<Animator>();
            PoseArms(rig.transform, animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
            PoseArms(rig.transform, animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
            animator.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);

            var targets = new Transform[6];
            targets[0] = Target(root, "Head", rig.transform.TransformPoint(new Vector3(0f, .85f, .065f)));
            targets[1] = Target(root, "Body", rig.transform.TransformPoint(new Vector3(0f, .52f, .085f)));
            targets[2] = LimbTarget(root, animator, "Left arm", HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
            targets[3] = LimbTarget(root, animator, "Right arm", HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
            targets[4] = LimbTarget(root, animator, "Left leg", HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
            targets[5] = LimbTarget(root, animator, "Right leg", HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);

            var puff = Node(root, "Snap sparks").gameObject.AddComponent<ParticleSystem>();
            var main = puff.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = .32f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.15f, .32f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.28f, .85f);
            main.startSize = new ParticleSystem.MinMaxCurve(.028f, .055f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .76f, .30f), new Color(.83f, .56f, 1f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 28;
            var automatic = puff.emission;
            automatic.enabled = false;
            ApplySnapMaterial(puff.GetComponent<ParticleSystemRenderer>());
            var output = root.gameObject.AddComponent<AudioSource>();
            output.playOnAwake = false;
            output.outputAudioMixerGroup = Load<AudioMixer>("Assets/Brototo/Gameplay/Resources/GameAudio.mixer")
                .FindMatchingGroups("Sound FX").Single();
            var table = root.gameObject.AddComponent<LaboratoryTable>();
            Set(table, ("rig", rig), ("snapSparks", puff), ("output", output),
                ("attachment", Load<AudioClip>("Assets/Brototo/Gameplay/Audio/MagicCombine.wav")),
                ("removal", Load<AudioClip>("Assets/Brototo/Gameplay/Audio/CollectPop.wav")));
            using var bind = new SerializedObject(table);
            ArrayField(bind.FindProperty("targets"), targets);
            bind.ApplyModifiedProperties();
            root.gameObject.SetActive(false);
            return table;
        }

        private static LaboratoryRevival BuildRevival(Transform laboratory, LaboratoryTable table)
        {
            LaboratoryAuthoring.RestrictPrefabOutlinesToModels();
            const string propFolder = "Assets/MonsterDigger/Art/Laboratory/RevivalControl";
            foreach (var model in new[] { "laboratory-revival-pedestal", "laboratory-revival-button-cap" })
            {
                string modelPath = $"{propFolder}/{model}/{model}.fbx";
                if (!AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Mesh>().Any(mesh => mesh.normals.Length != mesh.vertexCount))
                    continue;
                var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
                importer.importNormals = ModelImporterNormals.Calculate;
                importer.SaveAndReimport();
            }
            if (laboratory.TryGetComponent<LaboratoryRevival>(out var existing))
            {
                using var installed = new SerializedObject(existing);
                ((Collider)installed.FindProperty("control").objectReferenceValue).isTrigger = true;
                var discharge = laboratory.Find("Pooled JMO discharge");
                if (discharge != null)
                    PrepareDischarge(discharge.gameObject);
                ArrayField(installed.FindProperty("benchCoils"), LightWorkbenchCoils(laboratory, propFolder));
                installed.ApplyModifiedProperties();
                SetRevivalSurfaces(existing, laboratory);
                return existing;
            }
            var prop = (GameObject)PrefabUtility.InstantiatePrefab(
                Load<GameObject>(propFolder + "/Revival Control.prefab"), laboratory);
            Undo.RegisterCreatedObjectUndo(prop, "Place physical revival control");
            var root = prop.transform;
            root.localScale = Vector3.one * .65f;
            Vector3 towardDoor = Vector3.ProjectOnPlane(table.transform.position - table.Target(0).position, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, towardDoor);
            Vector3 foot = table.transform.position;
            float floor = laboratory.position.y;
            float side = Vector3.Dot(right, laboratory.right) > 0 ? 1f : -1f;
            root.SetPositionAndRotation(new Vector3(foot.x, floor, foot.z) + right * (side * 1.0f) + towardDoor * -.20f,
                Quaternion.LookRotation(-towardDoor));
            var cap = root.Find("Button Cap");
            var hit = Undo.AddComponent<BoxCollider>(cap.gameObject);
            hit.isTrigger = true;
            var bounds = cap.GetComponentsInChildren<MeshRenderer>().OrderByDescending(item => item.bounds.size.x).First();
            var worldBounds = bounds.bounds;
            hit.center = cap.InverseTransformPoint(worldBounds.center);
            hit.size = Vector3.one * (worldBounds.size.x / cap.lossyScale.x * 1.1f);

            var profile = Load<Brototo.Lighting.LightingSettings>("Assets/MonsterDigger/Art/Lighting/CemeteryNight.asset");
            var left = Node(root, "Left electrode");
            var rightCore = Node(root, "Right electrode");
            left.localPosition = new Vector3(-.275f, .92f, .137f);
            rightCore.localPosition = new Vector3(.275f, .92f, .137f);
            var cores = new[] { left.gameObject.AddComponent<FakeLightSource>(), rightCore.gameObject.AddComponent<FakeLightSource>() };
            foreach (var core in cores)
                core.Configure(profile, new Color(.80f, .37f, 1f), .22f, .23f, true);

            var lighting = Node(laboratory, "Warm workbench key");
            lighting.position = foot + Vector3.up * 1.62f + towardDoor * .42f - right * .36f;
            var key = lighting.gameObject.AddComponent<Light>();
            key.type = LightType.Point;
            key.color = new Color(1f, .77f, .50f);
            key.range = 3.1f;
            key.shadows = LightShadows.None;
            key.enabled = false;

            var sparkFx = (GameObject)PrefabUtility.InstantiatePrefab(
                Load<GameObject>(Jmo + "CFXR Prefabs/Electric/CFXR2 Sparks Hit Omni.prefab"), laboratory);
            sparkFx.name = "Pooled JMO discharge";
            sparkFx.transform.localScale *= .40f;
            PrepareDischarge(sparkFx);

            var arc = Node(laboratory, "Electrode arc").gameObject.AddComponent<LineRenderer>();
            string materialPath = propFolder + "/ElectrodeArc.mat";
            var arcMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (arcMaterial == null)
            {
                arcMaterial = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(arcMaterial, materialPath);
            }
            arc.sharedMaterial = arcMaterial;
            arc.positionCount = 10;
            arc.startColor = new Color(.84f, .71f, 1f, .96f);
            arc.endColor = new Color(.64f, .33f, 1f, .86f);
            arc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            arc.enabled = false;

            var landing = Node(laboratory, "Revival floor landing");
            var gathering = Node(laboratory, "Creature gathering spot");
            landing.position = new Vector3(foot.x, floor + .045f, foot.z) + towardDoor * .76f;
            gathering.position = landing.position + towardDoor * 1.1f - right * (side * 1.1f);
            gathering.rotation = Quaternion.LookRotation(towardDoor);
            var output = Node(laboratory, "Revival audio").gameObject.AddComponent<AudioSource>();
            output.playOnAwake = false;
            output.outputAudioMixerGroup = Load<AudioMixer>("Assets/Brototo/Gameplay/Resources/GameAudio.mixer")
                .FindMatchingGroups("Sound FX").Single();
            var sequence = Undo.AddComponent<LaboratoryRevival>(laboratory.gameObject);
            var walk = AssetDatabase.LoadAllAssetsAtPath("Assets/MonsterDigger/Art/ReferenceHumanoid/Animations/DwarfWalk.fbx")
                .OfType<AnimationClip>().First(asset => asset.humanMotion && !asset.name.StartsWith("__preview__", StringComparison.Ordinal));
            const string audio = "Assets/Brototo/Gameplay/Audio/";
            Set(sequence, ("cap", cap), ("leftCoil", left), ("rightCoil", rightCore), ("landing", landing),
                ("gathering", gathering), ("control", hit), ("workLight", key), ("arc", arc),
                ("sparks", sparkFx.GetComponentInChildren<ParticleSystem>(true)), ("audioSource", output), ("walk", walk),
                ("click", Load<AudioClip>(audio + "CollectPop.wav")), ("charged", Load<AudioClip>(audio + "MagicCombine.wav")),
                ("success", Load<AudioClip>(audio + "StarChimeFinish.wav")));
            using var fields = new SerializedObject(sequence);
            ArrayField(fields.FindProperty("coilCores"), cores);
            ArrayField(fields.FindProperty("benchCoils"), LightWorkbenchCoils(laboratory, propFolder));
            fields.ApplyModifiedProperties();
            SetRevivalSurfaces(sequence, laboratory);
            return sequence;
        }

        private static void SetRevivalSurfaces(LaboratoryRevival sequence, Transform laboratory)
        {
            var bolts = Load<Material>(Jmo + "CFXR Assets/Graphics/cfxr line loop electric hdr ab.mat");

            var capsule = laboratory.Find("Liquid Capsule").GetComponentInChildren<Renderer>();
            const string capsulePath = "Assets/MonsterDigger/Art/Laboratory/LiquidCapsule/Liquid Surface.mat";
            var liquid = AssetDatabase.LoadAssetAtPath<Material>(capsulePath);
            if (liquid == null)
            {
                liquid = new Material(Shader.Find("Monster Digger/Capsule Liquid"));
                liquid.SetTexture("_BaseMap", capsule.sharedMaterial.GetTexture("_BaseMap"));
                AssetDatabase.CreateAsset(liquid, capsulePath);
            }
            Bounds volume = capsule.bounds;
            liquid.SetVector("_GlassVolume", new Vector4(volume.center.x, volume.center.z, volume.min.y, volume.size.y));
            EditorUtility.SetDirty(liquid);
            Undo.RecordObjects(new Object[] { sequence, capsule }, "Wire liquid and JMO lightning");
            capsule.sharedMaterial = liquid;
            PrefabUtility.RecordPrefabInstancePropertyModifications(capsule);
            Set(sequence, ("benchArcMaterial", bolts), ("capsule", capsule),
                ("landingContact", Load<AudioClip>("Assets/MonsterDigger/Art/Gravedigger/Feedback/ShovelImpact.wav")));
            using var phases = new SerializedObject(sequence);
            phases.FindProperty("wakeDuration").floatValue = 1.10f;
            phases.FindProperty("showcaseDuration").floatValue = .70f;
            phases.FindProperty("descentDuration").floatValue = .76f;
            var light = (Light)phases.FindProperty("workLight").objectReferenceValue;
            phases.ApplyModifiedProperties();
            Undo.RecordObject(light, "Balance the workshop key");
            light.color = new Color(1f, .85f, .69f);
        }

        private static void PrepareDischarge(GameObject sparks)
        {
            foreach (var lamp in sparks.GetComponentsInChildren<Light>(true))
                lamp.gameObject.SetActive(false);
            foreach (var effect in sparks.GetComponentsInChildren<CartoonFX.CFXR_Effect>(true))
            {
                effect.clearBehavior = CartoonFX.CFXR_Effect.ClearBehavior.None;
                effect.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(effect);
            }
            foreach (var emitter in sparks.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = emitter.main;
                main.playOnAwake = false;
                main.stopAction = ParticleSystemStopAction.None;
                main.maxParticles = Mathf.Min(main.maxParticles, 32);
                PrefabUtility.RecordPrefabInstancePropertyModifications(emitter);
            }
        }

        private static Renderer[] LightWorkbenchCoils(Transform laboratory, string folder)
        {
            var coils = laboratory.Cast<Transform>().Where(node => node.name.StartsWith("Tesla Coil", StringComparison.Ordinal))
                .Select(node => node.GetComponentInChildren<MeshRenderer>()).Where(renderer => renderer != null).ToArray();
            if (coils.Length == 0)
                return coils;
            string path = folder + "/Workbench Coils.mat";
            var coating = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (coating == null)
            {
                string maskPath = folder + "/WorkbenchCoilEmission.png";
                var mesh = coils[0].GetComponent<MeshFilter>().sharedMesh;
                const int size = 256;
                var pixels = new Color32[size * size];
                var positions = mesh.vertices;
                var uv = mesh.uv;
                var indices = mesh.triangles;
                var world = coils[0].transform;
                float threshold = coils[0].bounds.min.y + coils[0].bounds.size.y * .748f;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                    float top = world.TransformPoint((positions[a] + positions[b] + positions[c]) / 3f).y;
                    if (top < threshold)
                        continue;
                    Vector2 v0 = uv[a] * size, v1 = uv[b] * size, v2 = uv[c] * size;
                    float Cross(Vector2 p, Vector2 q) => p.x * q.y - p.y * q.x;
                    float det = Cross(v1 - v0, v2 - v0);
                    if (Mathf.Abs(det) < .0001f)
                        continue;
                    int xMin = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(v0.x, v1.x, v2.x)), 0, size - 1);
                    int yMin = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(v0.y, v1.y, v2.y)), 0, size - 1);
                    int xMax = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(v0.x, v1.x, v2.x)), 0, size - 1);
                    int yMax = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(v0.y, v1.y, v2.y)), 0, size - 1);
                    for (int y = yMin; y <= yMax; y++)
                    for (int x = xMin; x <= xMax; x++)
                    {
                        Vector2 point = new Vector2(x + .5f, y + .5f) - v0;
                        float u = Cross(point, v2 - v0) / det, v = Cross(v1 - v0, point) / det;
                        if (u >= -.024f && v >= -.024f && u + v <= 1.024f)
                            pixels[y * size + x] = new Color32(255, 255, 255, 255);
                    }
                }
                var mask = new Texture2D(size, size, TextureFormat.RGB24, false, true);
                mask.SetPixels32(pixels);
                mask.Apply();
                System.IO.File.WriteAllBytes(maskPath, mask.EncodeToPNG());
                Object.DestroyImmediate(mask);
                AssetDatabase.ImportAsset(maskPath, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(maskPath);
                importer.sRGBTexture = false;
                importer.SaveAndReimport();
                coating = new Material(coils[0].sharedMaterial);
                coating.SetTexture("_EmissionMap", Load<Texture2D>(maskPath));
                AssetDatabase.CreateAsset(coating, path);
            }
            coating.SetColor("_EmissionColor", new Color(.36f, .12f, .60f));
            coating.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            coating.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(coating);
            foreach (var renderer in coils)
            {
                Undo.RecordObject(renderer, "Bring Tesla sphere material to life");
                renderer.sharedMaterial = coating;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            return coils;
        }

        private static float FindTableHeight(MeshCollider collider, Vector3 position, float top)
        {
            var ray = new Ray(new Vector3(position.x, top + .20f, position.z), Vector3.down);
            if (collider.Raycast(ray, out RaycastHit hit, 3f))
                return hit.point.y;
            return top - .32f;
        }

        private static void ApplySnapMaterial(ParticleSystemRenderer renderer)
        {
            Undo.RecordObject(renderer, "Set JMO assembly sparks");
            renderer.sharedMaterial = Load<Material>(SnapMaterial);
        }

        private static void PoseArms(Transform rig, Animator avatar, HumanBodyBones shoulder, HumanBodyBones elbow, HumanBodyBones hand)
        {
            Transform upper = avatar.GetBoneTransform(shoulder);
            Transform lower = avatar.GetBoneTransform(elbow);
            Transform wrist = avatar.GetBoneTransform(hand);
            float side = Mathf.Sign(rig.InverseTransformPoint(upper.position).x);
            PointBone(upper, lower, rig.TransformDirection(new Vector3(side * .45f, -.87f, .06f)));
            PointBone(lower, wrist, rig.TransformDirection(new Vector3(-side * .20f, -.95f, .12f)));
        }

        private static void PointBone(Transform bone, Transform child, Vector3 direction)
        {
            bone.rotation = Quaternion.FromToRotation(child.position - bone.position, direction) * bone.rotation;
            PrefabUtility.RecordPrefabInstancePropertyModifications(bone);
        }

        private static Transform Target(Transform parent, string name, Vector3 position)
        {
            var point = Node(parent, name + " Target");
            point.position = position;
            return point;
        }

        private static Transform LimbTarget(Transform parent, Animator rig, string name, HumanBodyBones a, HumanBodyBones b)
        {
            return Target(parent, name, Vector3.Lerp(rig.GetBoneTransform(a).position, rig.GetBoneTransform(b).position, .27f));
        }

        private static LaboratoryAssemblyUI BuildUI(Transform parent, LaboratoryController laboratory,
            GravediggerExploration exploration, EconomyState economy, LaboratoryTable table, LaboratorySlotVisuals existingSlots = null)
        {
            var root = NewRect(parent, "Laboratory Assembly HUD");
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Install the Stone laboratory interface");
            var canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 25;
            var scaler = root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            root.gameObject.AddComponent<GraphicRaycaster>();
            var group = root.gameObject.AddComponent<CanvasGroup>();
            var ui = root.gameObject.AddComponent<LaboratoryAssemblyUI>();
            var safe = Stretch(NewRect(root, "Safe Area"));
            safe.gameObject.AddComponent<FoundationSafeArea>();

            var back = SmallButton(safe, "Exit", TopLeft, new Vector2(61f, -65f), 90f);
            back.transform.Find("Icon").GetComponent<Image>().sprite = Stone("Demo/Demo_Icon/Icon_PictoIcon_Close.Png");
            TMP_Text coins = BuildWallet(safe);
            var title = Instantiate(NativeDemo + "Label_Title_Ribbon_Brown", safe, "Laboratory title");
            Anchor(title, new Vector2(.5f, 1f), Middle, new Vector2(-57f, -83f), 1f);
            title.sizeDelta = new Vector2(448, 126);
            foreach (var image in title.GetComponentsInChildren<Image>(true))
                image.enabled = false;
            var plaque = Painted(title, "Painted title", "TitlePlaque");
            plaque.transform.SetAsFirstSibling();
            Stretch(plaque.rectTransform);
            TitleText(title);
            DisableRaycasts(title);

            var lower = NewRect(safe, "Inventory and statistics");
            Region(lower, new Vector2(.024f, .014f), new Vector2(.976f, .375f));
            Stretch(Painted(lower, "Stone workbench interface", "WorkbenchFrame").rectTransform);

            TMP_FontAsset font = title.GetComponentInChildren<TMP_Text>().font;
            var tabs = new Button[4];
            var selections = new Image[4];
            string[] categories = { "Head", "Torso", "LeftArm", "LeftLeg" };
            for (int i = 0; i < tabs.Length; i++)
            {
                var tab = Instantiate(NativeButtons + "Button_IconType-MainButton_Purple", lower, categories[i] + " category");
                Anchor(tab, new Vector2(.14f + i * .24f, .885f), Middle, Vector2.zero, 1f);
                tab.sizeDelta = new Vector2(195f, 115f);
                var image = tab.Find("Icon").GetComponent<Image>();
                Anchor(image.rectTransform, Middle, Middle, Vector2.zero, 1f);
                image.rectTransform.sizeDelta = new Vector2(166f, 141f);
                image.rectTransform.anchoredPosition = new Vector2(0f, 7f);
                image.preserveAspect = true;
                image.raycastTarget = false;
                image.sprite = CategoryIcon(i);
                tabs[i] = PrepButton(tab);
                foreach (var nativeImage in tab.GetComponentsInChildren<Image>(true))
                    if (nativeImage != image)
                        nativeImage.enabled = false;
                var normal = Painted(tab, "Purple category", "TabRest");
                Stretch(normal.rectTransform);
                normal.transform.SetAsFirstSibling();
                normal.raycastTarget = true;
                tabs[i].targetGraphic = normal;
                tabs[i].transition = Selectable.Transition.None;
                selections[i] = Painted(tab, "Gold selection", "TabGold");
                Stretch(selections[i].rectTransform);
                selections[i].transform.SetSiblingIndex(normal.transform.GetSiblingIndex() + 1);
                selections[i].enabled = false;
                StyleCategory(tabs[i], selections[i], i);
            }

            var cards = new LaboratoryPartCard[4];
            for (int i = 0; i < cards.Length; i++)
            {
                var card = Frame(lower, $"Part {i + 1}", new Color(.23f, .13f, .34f));
                Anchor(card, new Vector2(.145f + i * .237f, .61f), Middle, Vector2.zero, 1f);
                card.sizeDelta = Vector2.one * 205f;
                card.GetComponent<Image>().raycastTarget = true;
                var image = Icon(card, "Part illustration", null, new Vector2(0f, 9f), Vector2.one * 189);
                var border = Painted(card, "Carved anatomy frame", "AnatomyFrame");
                border.color = new Color(.87f, .82f, .92f, .29f);
                Stretch(border.rectTransform);
                var count = Badge(card, new Vector2(65f, -74f), "x0", 1f);
                count.enableAutoSizing = true;
                count.fontSizeMin = 30f;
                count.fontSizeMax = 53f;
                cards[i] = card.gameObject.AddComponent<LaboratoryPartCard>();
                Set(cards[i], ("owner", ui), ("image", image), ("count", count));
                StyleCard(card);
            }
            var previous = SmallButton(lower, "Previous page", new Vector2(0f, .61f), new Vector2(49, 0), 114f);
            var next = SmallButton(lower, "Next page", new Vector2(1f, .61f), new Vector2(-49, 0), 114f);
            previous.transform.Find("Icon").GetComponent<Image>().sprite = Picto("Arrow_Prev");
            next.transform.Find("Icon").GetComponent<Image>().sprite = Picto("Arrow_Next");

            var power = Stat(lower, font, "Power", Item("Sword_A"), .178f, 32, new Color(1f, .58f, .32f));
            var speed = Stat(lower, font, "Speed", Picto("Arrow_Next"), .5f, 22, new Color(.55f, .88f, 1f), true);
            var health = Stat(lower, font, "Health", Picto("Heart"), .822f, 70, new Color(.67f, 1f, .37f));
            var revive = LabelButton(lower, "REVIVE", "Green", new Vector2(.5f, .129f), new Vector2(790, 160), 61);
            revive.interactable = false;
            revive.transition = Selectable.Transition.None;
            foreach (var image in revive.GetComponentsInChildren<Image>(true))
                image.enabled = false;
            var greenFace = Painted(revive.transform, "Green powered surface", "ReviveFace");
            Stretch(greenFace.rectTransform);
            greenFace.transform.SetAsFirstSibling();
            greenFace.raycastTarget = true;
            revive.targetGraphic = greenFace;
            var reviveLabel = revive.GetComponentInChildren<TMP_Text>();
            reviveLabel.rectTransform.anchoredPosition = new Vector2(28f, 0f);
            reviveLabel.rectTransform.sizeDelta = new Vector2(470f, 88f);
            Icon(revive.transform, "Revive lightning", Item("Energy"), new Vector2(-254f, 0f), Vector2.one * 91f);
            var reviveFace = revive.gameObject.AddComponent<CanvasGroup>();

            var world = Stretch(NewRect(root, "Table targets"));
            world.SetAsFirstSibling();
            var slots = new Button[6];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = LaboratorySlotAuthoring.HitArea(world, i);
            var ghost = NewRect(root, "Dragged preview").gameObject.AddComponent<Image>();
            ghost.rectTransform.sizeDelta = Vector2.one * 147;
            ghost.preserveAspect = true;
            ghost.raycastTarget = false;
            ghost.gameObject.SetActive(false);
            Set(ui, ("laboratory", laboratory), ("exploration", exploration), ("table", table), ("economy", economy),
                ("group", group), ("worldMarkers", world), ("slotVisuals", existingSlots ?? LaboratorySlotAuthoring.Build(table)),
                ("back", back), ("previous", previous), ("next", next),
                ("bagCell", Stone("Components/Frame/frame_basicframe_square03_White.png")),
                ("hand", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Brototo/Gameplay/Art/DailyRewardHand.png")),
                ("closeIcon", Stone("Demo/Demo_Icon/Icon_PictoIcon_Close.Png")),
                ("video", Picto("Video")),
                ("dragIcon", ghost), ("coins", coins), ("power", power), ("speed", speed), ("health", health),
                ("reviveFace", reviveFace), ("revive", revive));
            using var bindings = new SerializedObject(ui);
            ArrayField(bindings.FindProperty("tabs"), tabs);
            ArrayField(bindings.FindProperty("tabSelection"), selections);
            ArrayField(bindings.FindProperty("slots"), slots);
            ArrayField(bindings.FindProperty("cards"), cards);
            bindings.ApplyModifiedProperties();
            root.gameObject.SetActive(false);
            return ui;
        }

        private static RectTransform Frame(Transform parent, string name, Color tint)
        {
            var frame = Instantiate(NativeFrame + "Frame_BasicFrame_Square03_White", parent, name);
            frame.GetComponent<Image>().color = tint;
            HideDemoText(frame);
            DisableRaycasts(frame);
            return frame;
        }

        private static Image Painted(Transform parent, string name, string image)
        {
            var graphic = Icon(parent, name, PaintedSprite(image), Vector2.zero, Vector2.zero);
            graphic.preserveAspect = false;
            return graphic;
        }

        private static Sprite PaintedSprite(string image)
        {
            string path = $"{Creatures}/PolishUI/{image}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Vector4 border = image == "InventoryCell" ? new Vector4(38, 36, 38, 36) : Vector4.zero;
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteBorder != border)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }
            return Load<Sprite>(path);
        }

        private static Sprite Item(string icon) => Load<Sprite>(
            "Assets/Layer Lab/GUI-TheStone/ResourceData/Sprites/Components/Icon_ItemIcons_(original)/Icon_ItemIcon_" + icon + ".Png");

        private static Sprite CategoryIcon(int category) => Load<Sprite>($"{Creatures}/Icons/" + (category switch
        {
            0 => "Skeleton_Head.png",
            1 => "Frankenstein_Torso.png",
            2 => "Frankenstein_LeftArm.png",
            _ => "Skeleton_LeftLeg.png"
        }));

        private static Image Icon(Transform parent, string name, Sprite sprite, Vector2 offset, Vector2 size)
        {
            var rect = NewRect(parent, name);
            Anchor(rect, Middle, Middle, offset, 1f);
            rect.sizeDelta = size;
            var picture = rect.gameObject.AddComponent<Image>();
            picture.sprite = sprite;
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            return picture;
        }

        private static LaboratoryGauge Stat(RectTransform parent, TMP_FontAsset font, string name,
            Sprite sprite, float x, float limit, Color color, bool doubleChevron = false)
        {
            var stat = NewRect(parent, name);
            Anchor(stat, new Vector2(x, .353f), Middle, Vector2.zero, 1f);
            stat.sizeDelta = new Vector2(285f, 75f);
            var emblem = Icon(stat, name + " icon", sprite, new Vector2(-108f, 17f), new Vector2(51, 51));
            if (doubleChevron)
            {
                emblem.color = color;
                Icon(stat, "Second chevron", sprite, new Vector2(-91f, 17f), new Vector2(51, 51)).color = color;
            }
            var number = TextAt(stat, font, name + " value", new Vector2(.82f, .76f), new Vector2(70, 38), 28f);
            var row = Instantiate("Prefabs_Component_Sliders/Slider02_BasicType_White", stat, name + " gauge");
            Anchor(row, new Vector2(.5f, .18f), Middle, Vector2.zero, 1f);
            row.sizeDelta = new Vector2(282, 35);
            DisableRaycasts(row);
            var slider = row.GetComponent<Slider>();
            slider.enabled = false;
            row.GetComponent<Image>().color = new Color(.24f, .16f, .34f);
            Image seed = slider.fillRect.GetComponent<Image>();
            Sprite fill = seed.sprite;
            seed.enabled = false;
            var segments = new Image[7];
            for (int i = 0; i < segments.Length; i++)
            {
                var image = Icon(row, $"Segment {i + 1}", fill, Vector2.zero, Vector2.zero);
                Region(image.rectTransform, new Vector2((i + .15f) / segments.Length, .20f),
                    new Vector2((i + .88f) / segments.Length, .80f));
                image.preserveAspect = false;
                image.color = color;
                image.type = Image.Type.Filled;
                image.fillMethod = Image.FillMethod.Horizontal;
                image.fillAmount = 0;
                segments[i] = image;
            }
            var gauge = stat.gameObject.AddComponent<LaboratoryGauge>();
            Set(gauge, ("number", number));
            using var data = new SerializedObject(gauge);
            ArrayField(data.FindProperty("segments"), segments);
            data.FindProperty("scale").floatValue = limit;
            data.ApplyModifiedProperties();
            StyleGauge(gauge, name);
            return gauge;
        }

        private static void StyleGauge(LaboratoryGauge gauge, string name)
        {
            var row = (RectTransform)gauge.transform.Find(name + " gauge");
            var track = row.GetComponent<Image>();
            Undo.RecordObjects(new Object[] { row, track }, "Use painted gauge track");
            row.sizeDelta = new Vector2(282f, 52f);
            track.sprite = PaintedSprite("GaugeTrack");
            track.type = Image.Type.Simple;
            track.color = Color.white;
            PrefabUtility.RecordPrefabInstancePropertyModifications(row);
            PrefabUtility.RecordPrefabInstancePropertyModifications(track);
            using var data = new SerializedObject(gauge);
            var number = (TMP_Text)data.FindProperty("number").objectReferenceValue;
            Undo.RecordObject(number, "Enlarge statistic label");
            number.fontSize = 34f;
            var segments = data.FindProperty("segments");
            Sprite sprite = PaintedSprite("Gauge" + name);
            for (int i = 0; i < segments.arraySize; i++)
            {
                var segment = (Image)segments.GetArrayElementAtIndex(i).objectReferenceValue;
                Undo.RecordObjects(new Object[] { segment, segment.rectTransform }, "Use painted gauge segment");
                segment.sprite = sprite;
                segment.color = new Color(.91f, .88f, .94f);
                Region(segment.rectTransform, new Vector2(.035f + .93f * i / segments.arraySize, .17f),
                    new Vector2(.035f + .93f * (i + .94f) / segments.arraySize, .83f));
            }
        }

        private static void TitleText(Transform title)
        {
            var label = title.GetComponentInChildren<TMP_Text>();
            label.text = "LABORATORY";
            label.enableAutoSizing = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.fontSize = 42f;
            label.rectTransform.sizeDelta = new Vector2(420f, 75f);
        }

        private static Button LabelButton(Transform parent, string name, string variant, Vector2 position, Vector2 size, float font)
        {
            var element = Instantiate(NativeButtons + "Button_TextType-MainButton_" + variant, parent, name);
            Anchor(element, position, Middle, Vector2.zero, 1f);
            element.sizeDelta = size;
            var label = element.GetComponentInChildren<TMP_Text>();
            label.text = name;
            label.fontSize = font;
            label.enableAutoSizing = false;
            label.raycastTarget = false;
            return PrepButton(element);
        }

        private static Button SmallButton(Transform parent, string name, Vector2 anchor, Vector2 offset, float size)
        {
            var element = Instantiate(NativeDemo + "Button_Close", parent, name);
            Anchor(element, anchor, Middle, offset, 1f);
            element.sizeDelta = Vector2.one * size;
            var picture = (RectTransform)element.Find("Icon");
            picture.anchoredPosition = Vector2.zero;
            picture.sizeDelta = Vector2.one * size * .58f;
            return PrepButton(element);
        }

        private static Button PrepButton(RectTransform element)
        {
            var button = element.GetComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.RemoveAllListeners();
            if (!element.TryGetComponent<ButtonPressBounce>(out _))
                element.gameObject.AddComponent<ButtonPressBounce>();
            return button;
        }

        private static TMP_Text TextAt(Transform parent, TMP_FontAsset font, string name, Vector2 anchor, Vector2 size, float fontSize)
        {
            var rect = NewRect(parent, name);
            Anchor(rect, anchor, Middle, Vector2.zero, 1f);
            rect.sizeDelta = size;
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.raycastTarget = false;
            label.alignment = TextAlignmentOptions.Center;
            label.font = font;
            label.fontSize = fontSize;
            label.color = new Color(1f, .88f, .69f);
            return label;
        }

        private static void Region(RectTransform transform, Vector2 min, Vector2 max)
        {
            transform.anchorMin = min;
            transform.anchorMax = max;
            transform.offsetMin = transform.offsetMax = Vector2.zero;
        }

        private static Transform Node(Transform parent, string name)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            return node;
        }

        private static void Set(Object component, params (string Key, Object Value)[] fields)
        {
            using var data = new SerializedObject(component);
            foreach (var (key, value) in fields)
                data.FindProperty(key).objectReferenceValue = value;
            data.ApplyModifiedProperties();
        }

        private static void ArrayField(SerializedProperty target, Object[] items)
        {
            target.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
                target.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path)
            ?? throw new InvalidOperationException($"Missing asset {path}.");
    }
}
