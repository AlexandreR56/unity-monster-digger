using System;
using System.Collections.Generic;
using System.Linq;
using Brototo.Gameplay;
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
                Set(controller, ("player", player), ("follow", view.GetComponent<PlayerCameraFollow>()),
                    ("view", view), ("assemblyView", assemblyCamera), ("entrance", terrace.Find("Laboratory Anchor")),
                    ("exploration", exploration), ("explorationEffects", effects), ("pause", pause),
                    ("canopy", laboratory.GetComponent<LaboratoryCanopy>()), ("explorationHud", hud),
                    ("assemblyUI", ui), ("table", table));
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
            using var settings = new SerializedObject(exploration);
            ArrayField(settings.FindProperty("anatomyCatalog"), parts);
            settings.ApplyModifiedProperties();
        }

        private static void FrameCamera(Camera view, LaboratoryTable table)
        {
            // Frame the actual table center and reserve the lower third for the inventory.
            Transform lab = view.transform.parent;
            Vector3 legs = (table.Target(4).position + table.Target(5).position) * .5f;
            Vector3 center = Vector3.Lerp(legs, table.Target(0).position, .48f);
            Vector3 position = center - lab.forward * 3.05f + Vector3.up * 2.65f + lab.right * .05f;
            Quaternion framing = Quaternion.LookRotation(center - position) * Quaternion.Euler(9f, 0f, 0f);
            Undo.RecordObjects(new Object[] { view, view.transform }, "Frame the assembly table");
            view.transform.SetPositionAndRotation(position, framing);
            view.fieldOfView = 50f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(view.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(view);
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
            GravediggerExploration exploration, EconomyState economy, LaboratoryTable table)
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
            back.transform.Find("Icon").GetComponent<Image>().sprite = Picto("Arrow_Prev");
            TMP_Text coins = BuildWallet(safe);
            var title = Instantiate(NativeDemo + "Label_Title_Ribbon_Brown", safe, "Laboratory title");
            Anchor(title, new Vector2(.5f, 1f), Middle, new Vector2(-80f, -80f), .88f);
            TitleText(title);
            DisableRaycasts(title);

            var lower = NewRect(safe, "Inventory and statistics");
            Region(lower, new Vector2(.022f, .018f), new Vector2(.978f, .345f));
            var frame = Instantiate(NativeFrame + "Frame_TopBar_Demo", lower, "Stone inventory panel");
            Stretch(frame);
            frame.GetComponent<Image>().color = new Color(.72f, .65f, .78f, .97f);
            HideDemoText(frame);
            DisableRaycasts(frame);

            TMP_FontAsset font = title.GetComponentInChildren<TMP_Text>().font;
            var tabs = new Button[4];
            string[] categories = { "HEADS", "BODIES", "ARMS", "LEGS" };
            for (int i = 0; i < tabs.Length; i++)
                tabs[i] = LabelButton(lower, categories[i], "Brown", new Vector2(.14f + i * .24f, .87f), new Vector2(225, 72), 31);

            var cards = new LaboratoryPartCard[4];
            for (int i = 0; i < cards.Length; i++)
            {
                var card = Instantiate(NativeFrame + "Frame_ItemFrame01_Demo_Brown", lower, $"Part {i + 1}");
                Anchor(card, new Vector2(.145f + i * .237f, .59f), Middle, Vector2.zero, 1f);
                card.sizeDelta = Vector2.one * 155f;
                card.GetComponent<Image>().raycastTarget = true;
                var image = card.Find("ItemIcon").GetComponent<Image>();
                image.rectTransform.sizeDelta = Vector2.one * 142;
                image.preserveAspect = true;
                image.raycastTarget = false;
                var count = Badge(card, new Vector2(49f, -55f), "0", .66f);
                var side = TextAt(card, font, "Side", new Vector2(.18f, .83f), new Vector2(45, 42), 29);
                cards[i] = card.gameObject.AddComponent<LaboratoryPartCard>();
                Set(cards[i], ("owner", ui), ("image", image), ("count", count), ("side", side));
            }
            var previous = SmallButton(lower, "Previous page", new Vector2(0f, .59f), new Vector2(18, 0), 58f);
            var next = SmallButton(lower, "Next page", new Vector2(1f, .59f), new Vector2(-18, 0), 58f);
            previous.transform.Find("Icon").GetComponent<Image>().sprite = Picto("Arrow_Prev");
            next.transform.Find("Icon").GetComponent<Image>().sprite = Picto("Arrow_Next");

            var (power, powerNumber) = Stat(lower, font, "POWER", .18f, 32);
            var (speed, speedNumber) = Stat(lower, font, "SPEED", .5f, 22);
            var (health, healthNumber) = Stat(lower, font, "HP", .82f, 70);
            var reserved = LabelButton(lower, "REVIVE", "Green", new Vector2(.5f, .10f), new Vector2(514, 74), 38);
            reserved.interactable = false;
            var status = TextAt(lower, font, "Requirements", new Vector2(.5f, .195f), new Vector2(820, 33), 26);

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
                ("group", group), ("worldMarkers", world), ("slotVisuals", LaboratorySlotAuthoring.Build(table)),
                ("back", back), ("previous", previous), ("next", next),
                ("dragIcon", ghost), ("status", status), ("coins", coins), ("power", power), ("speed", speed), ("health", health),
                ("powerValue", powerNumber), ("speedValue", speedNumber), ("healthValue", healthNumber));
            using var bindings = new SerializedObject(ui);
            ArrayField(bindings.FindProperty("tabs"), tabs);
            ArrayField(bindings.FindProperty("slots"), slots);
            ArrayField(bindings.FindProperty("cards"), cards);
            bindings.ApplyModifiedProperties();
            root.gameObject.SetActive(false);
            return ui;
        }

        private static (Slider, TMP_Text) Stat(RectTransform parent, TMP_FontAsset font, string name, float x, float limit)
        {
            var label = TextAt(parent, font, name, new Vector2(x - .05f, .382f), new Vector2(175, 44), 26);
            label.text = name;
            var number = TextAt(parent, font, name + " value", new Vector2(x + .108f, .382f), new Vector2(71, 44), 26);
            var row = Instantiate("Prefabs_Component_Sliders/Slider02_BasicType_Demo_Orange", parent, name + " gauge");
            Anchor(row, new Vector2(x, .298f), Middle, Vector2.zero, 1f);
            row.sizeDelta = new Vector2(234, 35);
            DisableRaycasts(row);
            var slider = row.GetComponent<Slider>();
            slider.minValue = 0;
            slider.maxValue = limit;
            slider.value = 0;
            return (slider, number);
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
