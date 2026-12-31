using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MonsterDigger.Exploration
{
    public sealed partial class CemeteryTerritoryStreaming
    {
        private Scene ignis;
        private InfernalLands ignisArea;
        internal MeshCollider IgnisSurface { get; private set; }
        internal InfernalBridge[] IgnisBridges => ignisArea.bridges;
        internal MeshCollider InfernalExit => ignisArea != null ? ignisArea.exit.BridgeSurface : null;
        internal UnityEngine.AI.NavMeshLinkInstance LinkInfernalExit(int type) =>
            ignisArea != null ? ignisArea.exit.LinkWhenOpen(type) : default;
        internal bool PlayerInIgnis => IgnisSurface != null && exploration.PlayerPosition.z >= moonGate.Shore;
        private Vector3 IgnisArrival => moonGate.ArrivalPosition + new Vector3(0,.02f,3);

        private bool TickIgnis()
        {
            if (titanor.isLoaded || moonGate == null) return false;
            if (ignis.isLoaded && moonGate.CanUnloadDestination(exploration.PlayerPosition) &&
                Time.unscaledTime >= retainForTravelUntil && !laboratory.InCombat &&
                !laboratory.HasCompanionBeyond(moonGate.Shore - 1f))
            {
                UnloadIgnis();
                return true;
            }
            if (!ignis.isLoaded && moonGate.ShouldPreload(exploration.PlayerPosition)) RequestIgnis();
            return operation != null;
        }

        private void RequestIgnis()
        {
            if (operation != null || ignis.isLoaded || Time.unscaledTime < retryAfter ||
                moonGate == null || !moonGate.CanLoadDestination) return;
            try
            {
                operation = SceneManager.LoadSceneAsync(moonGate.DestinationScene, LoadSceneMode.Additive);
                if (operation == null) throw new InvalidOperationException("No Ignis load operation.");
                operation.completed += FinishIgnisLoading;
            }
            catch (Exception exception)
            {
                retryAfter = Time.unscaledTime + 2f;
                Debug.LogError($"[Monster Digger] Could not load Ignis. {exception.Message}", this);
            }
        }

        private void FinishIgnisLoading(AsyncOperation load)
        {
            operation = null;
            ignis = SceneManager.GetSceneByPath(moonGate.DestinationScene);
            if (ignis.isLoaded)
            {
                foreach (var root in ignis.GetRootGameObjects())
                {
                    if (!root.TryGetComponent(out InfernalLands area) ||
                        !root.TryGetComponent(out MeshCollider surface) || !moonGate.ConnectDestination(surface)) continue;
                    IgnisSurface = surface;
                    ignisArea = area;
                    area.Bind(this, exploration, laboratory);
                    laboratory.BindIgnis(area);
                    laboratory.BindTreasures(root);
                    InvalidateNavigation();
                    return;
                }
                UnloadIgnis();
            }
            retryAfter = Time.unscaledTime + 10f;
            Debug.LogError("[Monster Digger] Ignis has no connected landing.", this);
        }

        private void UnloadIgnis()
        {
            moonGate.CloseDestination();
            if (ignisArea != null) laboratory.BindIgnis(null);
            ignisArea = null;
            IgnisSurface = null;
            InvalidateNavigation();
            operation = SceneManager.UnloadSceneAsync(ignis);
            if (operation != null) operation.completed += FinishIgnisUnloading;
        }

        private void FinishIgnisUnloading(AsyncOperation unload)
        {
            operation = null;
            ignis = default;
        }
    }
}
