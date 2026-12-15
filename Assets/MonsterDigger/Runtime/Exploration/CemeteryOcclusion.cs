using System;
using System.Collections.Generic;
using MonsterDigger.Creatures;
using UnityEngine;
using UnityEngine.Rendering;

namespace MonsterDigger.Exploration
{
    [DefaultExecutionOrder(110)]
    public sealed class CemeteryOcclusion : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Transform player;
        [SerializeField] private GravediggerExploration exploration;
        [SerializeField] private Transform scenery;
        [SerializeField] private Material fadeTemplate;
        [SerializeField, Range(.25f, .40f)] private float obscuringOpacity = .32f;
        [SerializeField, Range(.15f, .30f)] private float fadeDuration = .20f;

        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        private readonly Dictionary<Mesh, (Vector3[] Vertices, int[] Indices)> geometry = new();
        private readonly Dictionary<Material, Material> fadeMaterials = new();
        private readonly Dictionary<Outline, int> suppressedOutlines = new();
        private readonly List<Obstacle> obstacles = new();
        private readonly List<Obstacle> nearby = new();
        private readonly List<Obstacle> fading = new();
        private readonly HashSet<Obstacle> blocked = new();
        private MaterialPropertyBlock tint;
        private LaboratoryController laboratory;
        private float timeToSample;
        private bool indexed;
        private const float SampleInterval = .075f;

        private sealed class Obstacle
        {
            public MeshRenderer Renderer;
            public Mesh Mesh;
            public Outline Outline;
            public Bounds Bounds;
            public bool FixedScenery;
            public Material[] Solid;
            public MaterialPropertyBlock[] OriginalBlocks;
            public float Opacity = 1f;
            public float LastBlocked;
        }

        private void Awake() => TryGetComponent(out laboratory);

        private void IndexScenery()
        {
            if (indexed || scenery == null || fadeTemplate == null)
                return;
            indexed = true;
            AddScenery(scenery);
        }

        internal void AddScenery(Transform root, Predicate<Transform> eligible = null)
        {
            if (root == null || fadeTemplate == null) return;
            bool fixedScenery = root.TryGetComponent<WolfForest>(out _);
            var roof = root.GetComponentInChildren<LaboratoryCanopy>(true)?.Roof;
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer == roof || (eligible != null && !eligible(renderer.transform)) ||
                    !renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null ||
                    !filter.sharedMesh.isReadable)
                    continue;
                Material surface = renderer.sharedMaterial;
                if (surface == null || (surface.shader != fadeTemplate.shader && !UsesDither(surface)) ||
                    surface.renderQueue >= (int)RenderQueue.Transparent || renderer.bounds.size.y < .24f)
                    continue;
                obstacles.Add(new Obstacle
                {
                    Renderer = renderer,
                    FixedScenery = fixedScenery, Bounds = renderer.bounds,
                    Mesh = filter.sharedMesh,
                    Outline = renderer.GetComponentInParent<Outline>()
                });
            }
        }

        internal void RemoveScenery(Transform root)
        {
            if (root == null) return;
            for (int i = obstacles.Count - 1; i >= 0; i--)
            {
                var obstacle = obstacles[i];
                if (obstacle.Renderer && !obstacle.Renderer.transform.IsChildOf(root)) continue;
                if (fading.Remove(obstacle)) Restore(obstacle);
                blocked.Remove(obstacle);
                nearby.Remove(obstacle);
                obstacles.RemoveAt(i);
                if (!obstacles.Exists(other => other.Mesh == obstacle.Mesh))
                    geometry.Remove(obstacle.Mesh);
            }
        }

        private void LateUpdate()
        {
            if (view == null || exploration == null || player == null)
                return;
            IndexScenery();
            float dt = Time.unscaledDeltaTime;
            bool exploring = !exploration.Suspended && Time.timeScale > 0f;
            timeToSample -= dt;
            if (timeToSample <= 0f)
            {
                timeToSample = SampleInterval;
                blocked.Clear();
                if (exploring)
                {
                    Vector3 feet = player.position;
                    Vector3? surface = exploration.DigSurface;
                    Vector3? reward = exploration.VisibleReward;
                    Vector3? escort = laboratory != null ? laboratory.EscortPosition : null;
                    CacheNearby(feet, surface, reward, escort);
                    Sample(feet + Vector3.up * .32f);
                    Sample(feet + Vector3.up * .84f);
                    Vector3 shoulders = feet + Vector3.up * .66f;
                    Vector3 shoulderOffset = view.transform.right * .18f;
                    Sample(shoulders + shoulderOffset);
                    Sample(shoulders - shoulderOffset);
                    if (surface is Vector3 point)
                    {
                        Vector3 opening = point + Vector3.up * .08f;
                        Vector3 side = view.transform.right * .44f;
                        Sample(opening);
                        Sample(opening + side);
                        Sample(opening - side);
                    }
                    if (reward is Vector3 piece)
                    {
                        Vector3 side = view.transform.right * .20f;
                        Vector3 up = view.transform.up * .19f;
                        Sample(piece);
                        Sample(piece + side);
                        Sample(piece - side);
                        Sample(piece + up);
                        Sample(piece - up);
                    }
                    if (laboratory != null && (laboratory.PlayerInNecropolis || laboratory.PlayerInForest))
                    {
                        var party = laboratory.Companions;
                        for (int i = 0; i < party.Count; i++)
                            if (!party[i].Record.Defeated) Sample(party[i].Position + Vector3.up * .57f);
                    }
                    else if (escort is Vector3 companion)
                        Sample(companion + Vector3.up * .57f);
                }
                foreach (Obstacle obstacle in blocked)
                {
                    obstacle.LastBlocked = Time.unscaledTime;
                    if (obstacle.Solid == null)
                        BeginFade(obstacle);
                }
            }

            for (int i = fading.Count - 1; i >= 0; i--)
            {
                Obstacle obstacle = fading[i];
                bool obscuring = exploring && Time.unscaledTime - obstacle.LastBlocked <= SampleInterval * 2.2f;
                float goal = obscuring ? obscuringOpacity : 1f;
                float opacity = Mathf.MoveTowards(obstacle.Opacity, goal,
                    dt * (1f - obscuringOpacity) / fadeDuration);
                if (opacity >= 1f && goal >= 1f)
                {
                    Restore(obstacle);
                    fading.RemoveAt(i);
                }
                else if (opacity != obstacle.Opacity)
                    SetOpacity(obstacle, opacity);
            }
        }

        private void CacheNearby(Vector3 feet, Vector3? surface, Vector3? reward, Vector3? escort)
        {
            var volume = new Bounds(view.transform.position, Vector3.zero);
            volume.Encapsulate(feet + Vector3.up);
            if (surface.HasValue) volume.Encapsulate(surface.Value);
            if (reward.HasValue) volume.Encapsulate(reward.Value);
            if (escort.HasValue) volume.Encapsulate(escort.Value + Vector3.up);
            if (laboratory != null && (laboratory.PlayerInNecropolis || laboratory.PlayerInForest))
            {
                var party = laboratory.Companions;
                for (int i = 0; i < party.Count; i++)
                    if (!party[i].Record.Defeated) volume.Encapsulate(party[i].Position + Vector3.up);
            }
            volume.Expand(1.2f);
            nearby.Clear();
            foreach (Obstacle obstacle in obstacles)
            {
                if (obstacle.FixedScenery && !volume.Intersects(obstacle.Bounds)) continue;
                MeshRenderer renderer = obstacle.Renderer;
                if (!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                    continue;
                obstacle.Bounds = renderer.bounds;
                if (volume.Intersects(obstacle.Bounds))
                    nearby.Add(obstacle);
            }
        }

        private void Sample(Vector3 point)
        {
            Vector3 screen = view.WorldToViewportPoint(point);
            if (screen.z <= 0f || screen.x <= 0f || screen.x >= 1f || screen.y <= 0f || screen.y >= 1f)
                return;
            FindObstructions(view.transform.position, point, blocked);
        }

        public bool IsObstructed(Vector3 origin, Vector3 point)
        {
            IndexScenery();
            return FindObstructions(origin, point, null);
        }

        private bool FindObstructions(Vector3 origin, Vector3 point, HashSet<Obstacle> hits)
        {
            Vector3 delta = point - origin;
            float limit = delta.magnitude - .04f;
            if (limit <= 0f)
                return false;
            var ray = new Ray(origin, delta.normalized);
            foreach (Obstacle obstacle in hits == null ? obstacles : nearby)
            {
                MeshRenderer renderer = obstacle.Renderer;
                if (hits == null && (!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy))
                    continue;
                if (hits != null && hits.Contains(obstacle))
                    continue;
                Bounds bounds = hits == null ? renderer.bounds : obstacle.Bounds;
                if (!bounds.IntersectRay(ray, out float entry) || entry >= limit)
                    continue;

                Mesh mesh = obstacle.Mesh;
                if (!geometry.TryGetValue(mesh, out var cached))
                {
                    cached = (mesh.vertices, mesh.triangles);
                    geometry.Add(mesh, cached);
                }
                Matrix4x4 local = renderer.transform.worldToLocalMatrix;
                Vector3 start = local.MultiplyPoint3x4(origin);
                Vector3 direction = local.MultiplyVector(ray.direction);
                for (int i = 0; i < cached.Indices.Length; i += 3)
                {
                    Vector3 a = cached.Vertices[cached.Indices[i]];
                    Vector3 b = cached.Vertices[cached.Indices[i + 1]];
                    Vector3 c = cached.Vertices[cached.Indices[i + 2]];
                    if (!Intersects(start, direction, a, b, c, out float depth) || depth >= limit)
                        continue;
                    if (hits == null)
                        return true;
                    hits.Add(obstacle);
                    break;
                }
            }
            return hits != null && hits.Count > 0;
        }

        private void BeginFade(Obstacle obstacle)
        {
            Outline outline = obstacle.Outline;
            if (outline != null)
            {
                if (suppressedOutlines.TryGetValue(outline, out int count))
                    suppressedOutlines[outline] = count + 1;
                else if (outline.enabled)
                {
                    outline.enabled = false;
                    suppressedOutlines.Add(outline, 1);
                }
            }

            MeshRenderer renderer = obstacle.Renderer;
            obstacle.Solid = renderer.sharedMaterials;
            if (obstacle.OriginalBlocks == null || obstacle.OriginalBlocks.Length != obstacle.Solid.Length)
                obstacle.OriginalBlocks = new MaterialPropertyBlock[obstacle.Solid.Length];
            var materials = new Material[obstacle.Solid.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                var original = obstacle.OriginalBlocks[i] ??= new MaterialPropertyBlock();
                renderer.GetPropertyBlock(original, i);
                materials[i] = GetFadeMaterial(obstacle.Solid[i]);
            }
            renderer.sharedMaterials = materials;
            fading.Add(obstacle);
        }

        private static bool UsesDither(Material material) => material.GetTag("MonsterDiggerOcclusion", false) == "Dither";

        private Material GetFadeMaterial(Material source)
        {
            if (source == null || source.shader != fadeTemplate.shader ||
                source.renderQueue >= (int)RenderQueue.Transparent)
                return source;
            if (fadeMaterials.TryGetValue(source, out Material material))
                return material;

            material = new Material(source);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlend", (float)BlendMode.One);
            material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.SetShaderPassEnabled("DepthOnly", false);
            fadeMaterials.Add(source, material);
            return material;
        }

        private void SetOpacity(Obstacle obstacle, float opacity)
        {
            obstacle.Opacity = opacity;
            tint ??= new MaterialPropertyBlock();
            if (!obstacle.Renderer)
                return;
            for (int i = 0; i < obstacle.Solid.Length; i++)
            {
                Material source = obstacle.Solid[i];
                if (source == null || (!fadeMaterials.ContainsKey(source) && !UsesDither(source)))
                    continue;
                MaterialPropertyBlock original = obstacle.OriginalBlocks[i];
                obstacle.Renderer.GetPropertyBlock(tint);
                Color color = original.HasColor(ColorId) ? original.GetColor(ColorId) :
                    tint.HasColor(ColorId) ? tint.GetColor(ColorId) : source.color;
                if (!original.isEmpty)
                    obstacle.Renderer.GetPropertyBlock(tint, i);
                color.a *= opacity;
                tint.SetColor(ColorId, color);
                obstacle.Renderer.SetPropertyBlock(tint, i);
            }
        }

        private static bool Intersects(Vector3 origin, Vector3 direction, Vector3 a, Vector3 b, Vector3 c, out float depth)
        {
            depth = 0;
            Vector3 span = b - a, edge = c - a;
            Vector3 p = Vector3.Cross(direction, edge);
            float determinant = Vector3.Dot(span, p);
            // Imported props can have millimetre mesh coordinates under a very large Transform.
            // Compare against a relative tolerance while preserving the world distance parameter.
            float tolerance = 1e-10f * span.sqrMagnitude * edge.sqrMagnitude * direction.sqrMagnitude;
            if (determinant * determinant <= tolerance) return false;
            float inverse = 1 / determinant;
            Vector3 from = origin - a;
            float u = Vector3.Dot(from, p) * inverse;
            if (u < 0 || u > 1) return false;
            Vector3 q = Vector3.Cross(from, span);
            float v = Vector3.Dot(direction, q) * inverse;
            if (v < 0 || u + v > 1) return false;
            depth = Vector3.Dot(edge, q) * inverse;
            return depth > 0;
        }

        private void Restore(Obstacle obstacle)
        {
            if (obstacle.Renderer)
            {
                obstacle.Renderer.sharedMaterials = obstacle.Solid;
                for (int i = 0; i < obstacle.Solid.Length; i++)
                {
                    MaterialPropertyBlock original = obstacle.OriginalBlocks[i];
                    obstacle.Renderer.SetPropertyBlock(original.isEmpty ? null : original, i);
                }
            }
            obstacle.Solid = null;
            obstacle.Opacity = 1f;
            Outline outline = obstacle.Outline;
            if (outline == null || !suppressedOutlines.TryGetValue(outline, out int count))
                return;
            if (count > 1)
                suppressedOutlines[outline] = count - 1;
            else
            {
                suppressedOutlines.Remove(outline);
                outline.enabled = true;
            }
        }

        private void OnDisable()
        {
            foreach (Obstacle obstacle in fading)
                Restore(obstacle);
            fading.Clear();
            blocked.Clear();
            timeToSample = 0f;
        }

        private void OnDestroy()
        {
            foreach (Material material in fadeMaterials.Values)
                Destroy(material);
        }
    }
}
