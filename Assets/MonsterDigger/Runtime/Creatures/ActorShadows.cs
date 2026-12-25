using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MonsterDigger.Creatures
{
    // Match Sylva's soft ground decals even on paths that don't receive URP shadows.
    internal sealed class ActorShadows
    {
        private const int Sides = 10;
        private readonly Mesh mesh = new() { name = "Actor contact shadows" };
        private readonly MeshRenderer renderer;
        private readonly List<Vector3> vertices = new(256);
        private readonly List<Color32> colors = new(256);
        private readonly List<int> triangles = new(768);
        private readonly Vector3[] rim = new Vector3[Sides];

        internal ActorShadows(Transform parent, Material shade)
        {
            var node = new GameObject(mesh.name);
            node.transform.SetParent(parent, true);
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = shade;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            mesh.MarkDynamic();
            for (int i = 0; i < Sides; ++i)
            {
                float angle = i * (2f * Mathf.PI / Sides);
                rim[i] = new Vector3(Mathf.Cos(angle), 0f, .72f * Mathf.Sin(angle));
            }
        }

        internal void Draw(Vector3 player, IReadOnlyList<CreatureArmy.Member> party,
            IReadOnlyList<ArmyCombat.Enemy> enemies)
        {
            renderer.enabled = true;
            vertices.Clear();
            Add(player, .65f);
            for (int i = 0; i < party.Count; ++i)
            {
                var member = party[i];
                if (!member.Record.Defeated && member.Motion.creature.gameObject.activeInHierarchy)
                    Add(member.Position, .60f);
            }
            for (int i = 0; i < enemies.Count; ++i)
            {
                var enemy = enemies[i];
                if (enemy.Dormant || enemy.Defeated || !enemy.Root.gameObject.activeInHierarchy) continue;
                Vector3 position = enemy.Position;
                if ((position - player).sqrMagnitude < 16f * 16f)
                    Add(position, .60f * enemy.Setup.scale);
            }

            // Only upload positions while the number of visible actors is stable.
            if (mesh.vertexCount != vertices.Count)
            {
                mesh.Clear();
                mesh.SetVertices(vertices);
                mesh.SetColors(colors, 0, vertices.Count);
                mesh.SetTriangles(triangles, 0, vertices.Count / (Sides + 1) * Sides * 3, 0);
            }
            else mesh.SetVertices(vertices);
        }

        internal void Hide() => renderer.enabled = false;

        private void Add(Vector3 center, float radius)
        {
            // Clear the transparent path ribbons and keep the gradient below the ankles.
            center.y += .035f;
            int start = vertices.Count;
            vertices.Add(center);
            for (int i = 0; i < Sides; ++i)
                vertices.Add(center + rim[i] * radius);
            if (colors.Count > start) return;
            colors.Add(new Color32(5, 3, 9, 172));
            for (int i = 0; i < Sides; ++i)
            {
                colors.Add(new Color32(5, 3, 9, 0));
                triangles.Add(start);
                triangles.Add(start + 1 + (i + 1) % Sides);
                triangles.Add(start + 1 + i);
            }
        }

        internal void Dispose()
        {
            if (renderer != null) Object.Destroy(renderer.gameObject);
            Object.Destroy(mesh);
        }
    }
}
