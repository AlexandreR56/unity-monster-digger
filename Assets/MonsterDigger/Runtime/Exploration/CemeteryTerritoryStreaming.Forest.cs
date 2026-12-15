using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MonsterDigger.Exploration
{
    public sealed partial class CemeteryTerritoryStreaming
    {
        private Scene forest;
        private WolfForest forestArea;
        private SwampWater forestWater;
        private CemeteryRoyalCrossing moonGate;
        internal MeshCollider MoonBridge => moonGate != null ? moonGate.BridgeSurface : null;
        internal UnityEngine.AI.NavMeshLinkInstance LinkMoon(int type) =>
            moonGate != null ? moonGate.LinkWhenOpen(type) : default;
        internal MeshCollider ForestSurface { get; private set; }
        internal bool PlayerInForest => ForestSurface != null && temple != null && exploration.PlayerPosition.z >= temple.Shore;
        private Vector3 ForestArrival => temple.ArrivalPosition + Vector3.forward * 3f + Vector3.up * .02f;

        internal void RememberTravelDestination() =>
            exploration.RememberTerritory(PlayerOnDestination, PlayerInSwamp, PlayerInNecropolis, PlayerInForest);

        private bool TickForest()
        {
            if (temple == null) return false;
            if (forest.isLoaded && temple.CanUnloadDestination(exploration.PlayerPosition) &&
                Time.unscaledTime >= retainForTravelUntil && !laboratory.HasCompanionBeyond(temple.Shore - 1f))
            {
                UnloadForest();
                return true;
            }

            if (!forest.isLoaded && temple.ShouldPreload(exploration.PlayerPosition))
            {
                RequestForest();
                return operation != null;
            }
            return false;
        }

        private void RequestForest()
        {
            if (operation != null || forest.isLoaded || Time.unscaledTime < retryAfter ||
                temple == null || !temple.CanLoadDestination) return;
            try
            {
                operation = SceneManager.LoadSceneAsync(temple.DestinationScene, LoadSceneMode.Additive);
                if (operation == null) throw new InvalidOperationException("No Sylva load operation.");
                operation.completed += FinishForestLoading;
            }
            catch (Exception exception)
            {
                retryAfter = Time.unscaledTime + 2f;
                Debug.LogError($"[Monster Digger] Could not load Sylva. {exception.Message}", this);
            }
        }

        private void FinishForestLoading(AsyncOperation load)
        {
            operation = null;
            forest = SceneManager.GetSceneByPath(temple.DestinationScene);
            if (forest.isLoaded)
            {
                foreach (var root in forest.GetRootGameObjects())
                {
                    if (!root.TryGetComponent(out WolfForest area) ||
                        !root.TryGetComponent(out MeshCollider surface) || !temple.ConnectDestination(surface)) continue;
                    ForestSurface = surface;
                    forestArea = area;
                    forestWater = root.GetComponent<SwampWater>();
                    moonGate = root.GetComponentInChildren<CemeteryRoyalCrossing>();
                    moonGate.Bind(this, exploration, laboratory);
                    laboratory.BindForest(area);
                    root.GetComponent<CemeteryMausoleum>().Bind(laboratory, exploration);
                    var wallet = laboratory.Sector.economy;
                    foreach (var chest in root.GetComponentsInChildren<GuardedCemeteryChest>(true))
                        chest.Bind(exploration, wallet, wallet.GetComponent<Brototo.Gameplay.CoinRewardFeedback>());
                    var parallax = root.GetComponentInChildren<CemeteryVoidParallax>();
                    if (parallax != null) parallax.Bind(exploration.View.transform);
                    if (occlusion != null) occlusion.AddScenery(root.transform, area.CanFade);
                    InvalidateNavigation();
                    return;
                }
                UnloadForest();
            }
            retryAfter = Time.unscaledTime + 10f;
            Debug.LogError("[Monster Digger] Sylva has no connected landing.", this);
        }

        private void UnloadForest()
        {
            temple.CloseDestination();
            if (occlusion != null && ForestSurface != null) occlusion.RemoveScenery(ForestSurface.transform);
            if (forestArea != null) laboratory.BindForest(null);
            moonGate = null;
            forestArea = null;
            forestWater = null;
            ForestSurface = null;
            InvalidateNavigation();
            operation = SceneManager.UnloadSceneAsync(forest);
            if (operation != null) operation.completed += FinishForestUnloading;
        }

        private void FinishForestUnloading(AsyncOperation unload)
        {
            operation = null;
            forest = default;
        }
    }
}
