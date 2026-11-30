using System.Collections.Generic;
using MonsterDigger.Creatures;
using UnityEngine;

namespace MonsterDigger.Exploration
{
    public sealed class CemeteryOcclusion : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Transform player;
        [SerializeField] private GravediggerExploration exploration;
        [SerializeField] private MeshRenderer[] trees;
        [SerializeField] private Material[] fadeMaterials;

        private readonly Dictionary<Mesh, (Vector3[] Vertices, int[] Indices)> geometry = new();
        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock tint;
        private MeshRenderer candidate, fading;
        private Material solid;
        private Outline outline;
        private bool outlineEnabled;
        private float opacity = 1f, interval;
        private LaboratoryController laboratory;

        private void Awake() => TryGetComponent(out laboratory);

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            interval -= dt;
            if (interval <= 0f)
            {
                interval = .11f;
                candidate = null;
                if (!exploration.Suspended)
                {
                    Vector3 origin = view.transform.position;
                    if (exploration.DigSurface is Vector3 point)
                    {
                        Vector3 opening = point + Vector3.up * .08f;
                        Vector3 side = view.transform.right * .46f;
                        candidate = FindObstruction(origin, opening) ??
                            FindObstruction(origin, opening + side) ?? FindObstruction(origin, opening - side);
                    }
                    candidate ??= FindObstruction(origin, player.position + Vector3.up * .76f);
                    candidate ??= FindObstruction(origin, player.position + Vector3.up * .43f);
                    if (candidate == null && laboratory != null && laboratory.EscortPosition is Vector3 creature)
                    {
                        Vector3 screen = view.WorldToViewportPoint(creature);
                        if (screen.z > 0f && screen.x > 0f && screen.x < 1f && screen.y > 0f && screen.y < 1f)
                            candidate = FindObstruction(origin, creature + Vector3.up * .57f);
                    }
                }
            }
            if (fading == null && candidate != null)
            {
                int index = System.Array.IndexOf(trees, candidate);
                if (index < 0) return;
                fading = candidate;
                solid = fading.sharedMaterial;
                outline = fading.GetComponentInParent<Outline>();
                outlineEnabled = outline != null && outline.enabled;
                if (outlineEnabled) outline.enabled = false;
                fading.sharedMaterial = fadeMaterials[index];
            }
            if (fading == null) return;
            opacity = Mathf.MoveTowards(opacity, candidate == fading ? .23f : 1f, 6.7f * dt);
            if (opacity >= 1f && candidate != fading)
            {
                ResetTree();
                return;
            }
            tint ??= new MaterialPropertyBlock();
            fading.GetPropertyBlock(tint);
            Color color = solid.color;
            color.a = opacity;
            tint.SetColor(ColorId, color);
            fading.SetPropertyBlock(tint);
        }

        public bool IsObstructed(Vector3 origin, Vector3 point) => FindObstruction(origin, point) != null;

        private MeshRenderer FindObstruction(Vector3 start, Vector3 point)
        {
            Vector3 delta = point - start;
            float best = delta.magnitude;
            var sight = new Ray(start, delta / Mathf.Max(.01f, best));
            MeshRenderer result = null;
            foreach (var tree in trees)
            {
                if (!tree.enabled || !tree.gameObject.activeInHierarchy ||
                    !tree.bounds.IntersectRay(sight, out float entry) || entry >= best)
                    continue;
                var filter = tree.GetComponent<MeshFilter>();
                Mesh mesh = filter.sharedMesh;
                if (!geometry.TryGetValue(mesh, out var cached))
                {
                    cached = (mesh.vertices, mesh.triangles);
                    geometry.Add(mesh, cached);
                }
                Matrix4x4 local = tree.worldToLocalMatrix;
                Vector3 origin = local.MultiplyPoint3x4(start);
                Vector3 direction = local.MultiplyVector(sight.direction);
                for (int i = 0; i < cached.Indices.Length; i += 3)
                {
                    Vector3 a = cached.Vertices[cached.Indices[i]], b = cached.Vertices[cached.Indices[i + 1]],
                        c = cached.Vertices[cached.Indices[i + 2]];
                    if (!Intersects(origin, direction, a, b, c, out float depth) || depth >= best - .02f)
                        continue;
                    best = depth;
                    result = tree;
                }
            }
            return result;
        }

        private static bool Intersects(Vector3 origin, Vector3 direction, Vector3 a, Vector3 b, Vector3 c, out float depth)
        {
            depth = 0;
            Vector3 span = b - a, edge = c - a;
            Vector3 p = Vector3.Cross(direction, edge);
            float determinant = Vector3.Dot(span, p);
            if (Mathf.Abs(determinant) < .00001f) return false;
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

        private void ResetTree()
        {
            if (fading == null) return;
            fading.SetPropertyBlock(null);
            fading.sharedMaterial = solid;
            if (outlineEnabled && outline != null) outline.enabled = true;
            fading = null;
            opacity = 1f;
        }

        private void OnDisable() => ResetTree();
    }
}
