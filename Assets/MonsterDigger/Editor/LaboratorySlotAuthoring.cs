using System;
using System.IO;
using System.Linq;
using MonsterDigger.Creatures;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static MonsterDigger.Editor.ExplorationHudAuthoring;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    public static class LaboratorySlotAuthoring
    {
        private const string Art = "Assets/MonsterDigger/Art/Creatures";
        private const string AtlasPath = Art + "/AssemblySlots.png";
        private const int TileSize = 128;
        private const int AtlasWidth = TileSize * 4;
        private const int AtlasHeight = TileSize * 2;
        private const int SlotCount = 6;

        [MenuItem("Tools/Monster Digger/Rebuild anatomical table silhouettes")]
        public static void Rebuild()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != CemeteryGroundAuthoring.ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open Main in Edit Mode.");
            var table = scene.GetRootGameObjects().Select(root => root.GetComponentInChildren<LaboratoryTable>(true))
                .Single(item => item != null);
            var ui = scene.GetRootGameObjects().Select(root => root.GetComponentInChildren<LaboratoryAssemblyUI>(true))
                .Single(item => item != null);

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            try
            {
                var next = Build(table);
                using var bindings = new SerializedObject(ui);
                var visuals = bindings.FindProperty("slotVisuals");
                var markers = (RectTransform)bindings.FindProperty("worldMarkers").objectReferenceValue;
                var slots = bindings.FindProperty("slots");
                for (int slot = 0; slot < slots.arraySize; slot++)
                {
                    var element = slots.GetArrayElementAtIndex(slot);
                    var old = (Button)element.objectReferenceValue;
                    var proxy = HitArea(markers, slot);
                    Undo.RegisterCreatedObjectUndo(proxy.gameObject, "Project anatomical touch target");
                    element.objectReferenceValue = proxy;
                    if (old != null)
                        Undo.DestroyObjectImmediate(old.gameObject);
                }
                if (visuals.objectReferenceValue is LaboratorySlotVisuals prior)
                    Undo.DestroyObjectImmediate(prior.gameObject);
                visuals.objectReferenceValue = next;
                bindings.ApplyModifiedProperties();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Could not save the anatomical silhouettes in Main.");
                Undo.CollapseUndoOperations(group);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
            Debug.Log("[Monster Digger] Six perspective-correct anatomical table silhouettes installed.");
        }

        internal static Button HitArea(RectTransform parent, int slot)
        {
            var node = NewRect(parent, $"{(AnatomicalSlot)slot} touch area");
            Anchor(node, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, 1f);
            var graphic = node.gameObject.AddComponent<Image>();
            graphic.color = Color.clear;
            graphic.raycastTarget = false;
            var button = node.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.interactable = false;
            return button;
        }

        internal static LaboratorySlotVisuals Build(LaboratoryTable table)
        {
            using var tableData = new SerializedObject(table);
            var rig = (MonsterRigBinder)tableData.FindProperty("rig").objectReferenceValue;
            Rect[] bounds = BakeAtlas(rig, table);
            Material material = GetMaterial();
            Mesh mesh = GetQuad();

            var parent = new GameObject("Anatomical silhouettes");
            parent.transform.SetParent(table.transform, false);
            Undo.RegisterCreatedObjectUndo(parent, "Add anatomical silhouettes");
            var component = parent.AddComponent<LaboratorySlotVisuals>();
            using var config = new SerializedObject(component);
            var renderers = config.FindProperty("silhouettes");
            var masks = config.FindProperty("masks");
            renderers.arraySize = masks.arraySize = SlotCount;
            for (int slot = 0; slot < SlotCount; slot++)
            {
                Rect shape = bounds[slot];
                var layer = new GameObject(((AnatomicalSlot)slot).ToString());
                layer.transform.SetParent(parent.transform, false);
                layer.transform.SetPositionAndRotation(rig.transform.TransformPoint(shape.center.x, shape.center.y, .025f),
                    rig.transform.rotation);
                var scale = rig.transform.lossyScale;
                layer.transform.localScale = new Vector3(shape.width * scale.x, shape.height * scale.y, 1f);
                layer.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = layer.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.enabled = false;
                renderers.GetArrayElementAtIndex(slot).objectReferenceValue = renderer;
                masks.GetArrayElementAtIndex(slot).rectValue = new Rect((slot % 4 * TileSize + .5f) / AtlasWidth,
                    (slot / 4 * TileSize + .5f) / AtlasHeight, (TileSize - 1f) / AtlasWidth, (TileSize - 1f) / AtlasHeight);
            }
            config.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return component;
        }

        private static Rect[] BakeAtlas(MonsterRigBinder rig, LaboratoryTable table)
        {
            var animator = rig.GetComponent<Animator>();
            var bitmap = new Texture2D(AtlasWidth, AtlasHeight, TextureFormat.RGB24, false, true);
            try
            {
                var pixels = new Color32[AtlasWidth * AtlasHeight];
                var bounds = new Rect[SlotCount];
                bounds[0] = PaintTile(Centered(rig, table.Target(0), new Vector2(.135f, .147f),
                    (-.46f, .96f), (.46f, .96f), (.79f, .72f), (.94f, .23f), (.86f, -.30f),
                    (.60f, -.63f), (.37f, -.74f), (.30f, -.93f), (-.30f, -.93f),
                    (-.37f, -.74f), (-.60f, -.63f), (-.86f, -.30f), (-.94f, .23f), (-.79f, .72f)), pixels, 0);
                bounds[1] = PaintTile(Centered(rig, table.Target(1), new Vector2(.148f, .164f),
                    (-.89f, .79f), (-.46f, .87f), (-.25f, .98f), (.25f, .98f), (.46f, .87f),
                    (.89f, .79f), (.99f, .54f), (.79f, .22f), (.65f, -.22f), (.79f, -.67f),
                    (.52f, -.91f), (-.52f, -.91f), (-.79f, -.67f), (-.65f, -.22f), (-.79f, .22f), (-.99f, .54f)), pixels, 1);
                bounds[2] = PaintTile(Arm(animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm,
                    HumanBodyBones.LeftHand), pixels, 2);
                bounds[3] = PaintTile(Arm(animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm,
                    HumanBodyBones.RightHand), pixels, 3);
                bounds[4] = PaintTile(Leg(animator, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg,
                    HumanBodyBones.LeftFoot), pixels, 4);
                bounds[5] = PaintTile(Leg(animator, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg,
                    HumanBodyBones.RightFoot), pixels, 5);

                bitmap.SetPixels32(pixels);
                bitmap.Apply(false);
                File.WriteAllBytes(AtlasPath, bitmap.EncodeToPNG());
                AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(AtlasPath);
                importer.sRGBTexture = false;
                importer.mipmapEnabled = false;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
                return bounds;
            }
            finally { Object.DestroyImmediate(bitmap); }
        }

        private static Vector2[] Centered(MonsterRigBinder rig, Transform target, Vector2 size,
            params (float X, float Y)[] profile)
        {
            Vector2 center = rig.transform.InverseTransformPoint(target.position);
            return Round(profile.Select(point => center + new Vector2(point.X * size.x, point.Y * size.y)).ToArray());
        }

        private static Vector2 Bone(Animator rig, HumanBodyBones bone) =>
            rig.transform.InverseTransformPoint(rig.GetBoneTransform(bone).position);

        private static Vector2[] Arm(Animator rig, HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones hand)
        {
            Vector2 shoulder = Bone(rig, upper), elbow = Bone(rig, lower), wrist = Bone(rig, hand);
            var direction = (wrist - elbow).normalized;
            var offset = Vector2.right * Mathf.Sign(shoulder.x) * .028f;
            return Sweep(
                (Vector2.Lerp(shoulder, elbow, .16f) + offset, .032f),
                (Vector2.Lerp(shoulder, elbow, .39f) + offset, .043f),
                (elbow + offset, .039f),
                (Vector2.Lerp(elbow, wrist, .60f) + offset, .035f),
                (wrist + offset, .029f),
                (wrist + offset + direction * .039f, .043f),
                (wrist + offset + direction * .072f, .036f),
                (wrist + offset + direction * .088f, .016f));
        }

        private static Vector2[] Leg(Animator rig, HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones foot)
        {
            Vector2 hip = Bone(rig, upper), knee = Bone(rig, lower), ankle = Bone(rig, foot);
            float side = Mathf.Sign(hip.x);
            return Sweep(
                (Vector2.Lerp(hip, knee, .34f), .046f),
                (Vector2.Lerp(hip, knee, .67f), .045f),
                (knee, .037f),
                (Vector2.Lerp(knee, ankle, .55f), .032f),
                (ankle, .030f),
                (ankle + new Vector2(side * .009f, -.032f), .052f),
                (ankle + new Vector2(side * .017f, -.064f), .047f),
                (ankle + new Vector2(side * .017f, -.079f), .034f));
        }

        private static Vector2[] Sweep(params (Vector2 Center, float Width)[] profile)
        {
            var perimeter = new Vector2[profile.Length * 2];
            for (int i = 0; i < profile.Length; i++)
            {
                Vector2 tangent = profile[Mathf.Min(i + 1, profile.Length - 1)].Center - profile[Mathf.Max(i - 1, 0)].Center;
                Vector2 side = new Vector2(tangent.y, -tangent.x).normalized * profile[i].Width;
                perimeter[i] = profile[i].Center + side;
                perimeter[perimeter.Length - 1 - i] = profile[i].Center - side;
            }
            return Round(perimeter);
        }

        private static Vector2[] Round(Vector2[] perimeter)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                var rounded = new Vector2[perimeter.Length * 2];
                for (int i = 0; i < perimeter.Length; i++)
                {
                    Vector2 a = perimeter[i], b = perimeter[(i + 1) % perimeter.Length];
                    rounded[2 * i] = Vector2.Lerp(a, b, .23f);
                    rounded[2 * i + 1] = Vector2.Lerp(a, b, .77f);
                }
                perimeter = rounded;
            }
            return perimeter;
        }

        private static Rect PaintTile(Vector2[] outline, Color32[] pixels, int slot)
        {
            Rect bounds = BoundsOf(outline);
            Vector2 padding = bounds.size * .105f + Vector2.one * .009f;
            bounds = Rect.MinMaxRect(bounds.xMin - padding.x, bounds.yMin - padding.y,
                bounds.xMax + padding.x, bounds.yMax + padding.y);
            var lengths = new float[outline.Length + 1];
            for (int i = 0; i < outline.Length; i++)
                lengths[i + 1] = lengths[i] + Vector2.Distance(outline[i], outline[(i + 1) % outline.Length]);
            float length = lengths[^1];
            float period = length / Mathf.Max(1, Mathf.RoundToInt(length / .034f));
            int start = slot % 4 * TileSize + slot / 4 * TileSize * AtlasWidth;
            for (int y = 0; y < TileSize; y++)
            for (int x = 0; x < TileSize; x++)
            {
                var sample = bounds.min + Vector2.Scale(bounds.size,
                    new Vector2(x / (TileSize - 1f), y / (TileSize - 1f)));
                float distanceSquared = float.PositiveInfinity, arc = 0;
                bool inside = false;
                for (int i = 0; i < outline.Length; i++)
                {
                    Vector2 a = outline[i], b = outline[(i + 1) % outline.Length];
                    Vector2 segment = b - a;
                    if ((a.y > sample.y) != (b.y > sample.y) &&
                        sample.x < (b.x - a.x) * (sample.y - a.y) / (b.y - a.y) + a.x)
                        inside = !inside;
                    float t = Mathf.Clamp01(Vector2.Dot(sample - a, segment) / Mathf.Max(.0000001f, segment.sqrMagnitude));
                    float distance = (sample - (a + segment * t)).sqrMagnitude;
                    if (distance < distanceSquared)
                    {
                        distanceSquared = distance;
                        arc = Mathf.Lerp(lengths[i], lengths[i + 1], t);
                    }
                }
                float distanceToContour = Mathf.Sqrt(distanceSquared);
                float dashGap = Mathf.Max(0, Mathf.Abs(Mathf.Repeat(arc, period) - period * .5f) - period * .23f);
                float dashDistance = Mathf.Sqrt(distanceSquared + dashGap * dashGap);
                pixels[start + y * AtlasWidth + x] = new Color(
                    Mathf.Clamp01(.5f + (inside ? distanceToContour : -distanceToContour) / .0035f),
                    1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.0031f, .0053f, dashDistance)),
                    1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.002f, .018f, distanceToContour)),
                    1f);
            }
            return bounds;
        }

        private static Rect BoundsOf(Vector2[] points)
        {
            Vector2 min = points[0], max = points[0];
            foreach (Vector2 point in points)
            {
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static Material GetMaterial()
        {
            const string path = Art + "/AssemblySilhouettes.mat";
            var shader = Shader.Find("Monster Digger/Assembly Silhouette");
            if (shader == null || !shader.isSupported)
                throw new InvalidOperationException("Assembly Silhouette shader is unavailable.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_ShapeAtlas", AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath));
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Mesh GetQuad()
        {
            const string path = Art + "/AssemblyQuad.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null)
                return mesh;
            mesh = new Mesh { name = "Assembly quad" };
            mesh.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
