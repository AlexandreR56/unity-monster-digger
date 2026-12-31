using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MonsterDigger.Exploration
{
    public sealed partial class CemeteryTerritoryStreaming
    {
        private Scene titanor;
        private CemeteryRoyalCrossing DevilGate => ignisArea != null ? ignisArea.exit : null;
        internal MeshCollider TitanorSurface { get; private set; }
        internal bool PlayerInTitanor => TitanorSurface != null && exploration.PlayerPosition.z >= DevilGate.Shore;
        private Vector3 TitanorArrival => DevilGate.ArrivalPosition + new Vector3(0,.02f,3);

        private bool TickTitanor()
        {
            if (DevilGate == null) return false;
            if (titanor.isLoaded && DevilGate.CanUnloadDestination(exploration.PlayerPosition) &&
                Time.unscaledTime >= retainForTravelUntil && !laboratory.InCombat &&
                !laboratory.HasCompanionBeyond(DevilGate.Shore - 1f))
            {
                UnloadTitanor();
                return true;
            }
            if (!titanor.isLoaded && DevilGate.ShouldPreload(exploration.PlayerPosition)) RequestTitanor();
            return operation != null;
        }

        private void RequestTitanor()
        {
            if (operation != null || titanor.isLoaded || Time.unscaledTime < retryAfter ||
                DevilGate == null || !DevilGate.CanLoadDestination) return;
            try
            {
                operation = SceneManager.LoadSceneAsync(DevilGate.DestinationScene, LoadSceneMode.Additive);
                if (operation == null) throw new InvalidOperationException("No Titanor load operation.");
                operation.completed += FinishTitanorLoading;
            }
            catch (Exception exception)
            {
                retryAfter = Time.unscaledTime + 2f;
                Debug.LogError($"[Monster Digger] Could not load Titanor. {exception.Message}", this);
            }
        }

        private void FinishTitanorLoading(AsyncOperation load)
        {
            operation = null;
            titanor = SceneManager.GetSceneByPath(DevilGate.DestinationScene);
            if (titanor.isLoaded)
            {
                foreach (var root in titanor.GetRootGameObjects())
                {
                    if (!root.TryGetComponent(out TitanRuins area) ||
                        !root.TryGetComponent(out MeshCollider surface) || !DevilGate.ConnectDestination(surface)) continue;
                    TitanorSurface = surface;
                    laboratory.BindTitanor(area);
                    laboratory.BindTreasures(root);
                    InvalidateNavigation();
                    return;
                }
                UnloadTitanor();
            }
            retryAfter = Time.unscaledTime + 10f;
            Debug.LogError("[Monster Digger] Titanor has no connected landing.", this);
        }

        private void UnloadTitanor()
        {
            DevilGate.CloseDestination();
            if (TitanorSurface != null) laboratory.BindTitanor(null);
            TitanorSurface = null;
            InvalidateNavigation();
            operation = SceneManager.UnloadSceneAsync(titanor);
            if (operation != null) operation.completed += FinishTitanorUnloading;
        }

        private void FinishTitanorUnloading(AsyncOperation unload)
        {
            operation = null;
            titanor = default;
        }
    }
}
