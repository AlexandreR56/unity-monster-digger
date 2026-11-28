using System;
using UnityEngine;

namespace Brototo.Gameplay
{
    /// <summary>Keeps QuickOutline's stencil and mesh preparation, with a pixel-sized fill.</summary>
    internal static class PixelOutline
    {
        private static Shader fillShader;

        internal static void AddToCharacter(GameObject character, Color color)
        {
            foreach (var renderer in character.GetComponentsInChildren<Renderer>())
            {
                Mesh mesh = renderer is SkinnedMeshRenderer skin ? skin.sharedMesh
                    : renderer is MeshRenderer && renderer.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
                if (mesh == null || !mesh.isReadable || renderer.GetComponent<global::Outline>() != null) continue;
                var outline = renderer.gameObject.AddComponent<global::Outline>();
                outline.OutlineMode = global::Outline.Mode.OutlineVisible;
                outline.OutlineColor = color;
                outline.OutlineWidth = 2f;
                SetFill(renderer, 2f, color);
            }
        }

        internal static void SetFill(Renderer renderer, float width, Color color)
        {
            if (fillShader == null) fillShader = Resources.Load<Shader>("Coins/PixelOutlineFill");
            if (fillShader == null) throw new InvalidOperationException("The pixel-outline shader is missing.");
            foreach (var material in renderer.sharedMaterials)
            {
                if (material == null || !material.HasProperty("_OutlineWidth")) continue;
                // QuickOutline owns this instance. Keep its mask and per-renderer lifecycle.
                material.shader = fillShader;
                material.SetColor("_OutlineColor", color);
                material.SetFloat("_OutlineWidth", width);
            }
        }
    }
}
