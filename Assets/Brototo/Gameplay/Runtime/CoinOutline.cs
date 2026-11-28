using UnityEngine;

namespace Brototo.Gameplay
{
    /// <summary>Keeps QuickOutline's mask/normals while giving pooled world coins a pixel-sized border.</summary>
    internal static class CoinOutline
    {
        internal static Renderer[] Configure(GameObject coin)
        {
            var renderers = coin.GetComponentsInChildren<Renderer>(true);
            foreach (var renderer in renderers) PixelOutline.SetFill(renderer, 3f, Color.black);
            return renderers;
        }

        internal static void SetVisible(Renderer[] renderers, bool visible)
        {
            // Toggle rendering rather than QuickOutline: no material reattachment on each pooled flight.
            foreach (var renderer in renderers)
                if (renderer != null && renderer.enabled != visible) renderer.enabled = visible;
        }
    }
}
