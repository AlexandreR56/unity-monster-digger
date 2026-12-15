using System;
using Brototo.Gameplay;
using MonsterDigger.Creatures;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace MonsterDigger.Exploration
{
    [DisallowMultipleComponent]
    public sealed class CemeteryTerritoryStreaming : MonoBehaviour
    {
        [SerializeField] private GravediggerExploration exploration;
        [SerializeField] private LaboratoryController laboratory;
        [SerializeField] private Collider bridgeBarrier;
        [SerializeField] private MeshCollider[] permanentSurfaces;
        [SerializeField] private string destinationScene;
        [SerializeField] private float farShore;
        [SerializeField, Min(1f)] private float preloadDistance = 13f;
        [SerializeField, Min(2f)] private float unloadDistance = 23f;
        [SerializeField] private Vector3 resumeCheckpoint = new Vector3(2.6f, .02f, 26.1f);

        private Scene territory;
        private MeshCollider territorySurface;
        private Scene swamp;
        private MeshCollider swampSurface;
        private CemeteryRoyalCrossing royalCrossing;
        private CemeteryOcclusion occlusion;
        private AsyncOperation operation;
        private float retryAfter;
        private float retainForTravelUntil;
        private float resumeUntil;
        private bool progressReady;

        internal int NavigationRevision { get; private set; }
        internal MeshCollider[] PermanentSurfaces => permanentSurfaces;
        internal MeshCollider TerritorySurface => territorySurface;
        internal MeshCollider RoyalBridgeSurface => royalCrossing != null ? royalCrossing.BridgeSurface : null;
        internal NavMeshLinkInstance LinkRoyalGate(int agentTypeId) =>
            royalCrossing != null ? royalCrossing.LinkWhenOpen(agentTypeId) : default;
        internal MeshCollider SwampSurface => swampSurface;
        internal bool Includes(Scene scene) => scene == gameObject.scene || scene == territory || scene == swamp;
        internal void InvalidateNavigation() => NavigationRevision++;
        internal bool PlayerOnDestination => territorySurface != null && exploration.PlayerPosition.z >= farShore;

        internal bool CanExcavateAt(Vector3 position)
        {
            // The authored deck has its own walk surface between the two earthen territories.
            if (Supports(permanentSurfaces[1], position) || Supports(RoyalBridgeSurface, position)) return false;
            return Supports(permanentSurfaces[0], position) || Supports(territorySurface, position);
        }

        private static bool Supports(MeshCollider surface, Vector3 position) =>
            surface != null && surface.Raycast(new Ray(position + Vector3.up * 2f, Vector3.down), out _, 4f);

        internal void ResumeSavedTerritory()
        {
            TryGetComponent(out occlusion);
            progressReady = true;
            if (exploration.ResumeAbandonedCemetery)
                resumeUntil = Time.time + 3f;
        }

        internal bool ReadyForTravel(Vector3 destination)
        {
            if (destination.z < farShore) return true;
            if (!exploration.GateOpened) return false;
            retainForTravelUntil = Time.unscaledTime + 10f;
            if (territorySurface != null) return true;
            RequestTerritory();
            return false;
        }

        private void Update()
        {
            if (!progressReady || !exploration.GateOpened || Time.timeScale <= 0f)
                return;
            if (resumeUntil > 0f)
            {
                if (Time.time >= resumeUntil || laboratory.ExplorationMotor.IsMoveRequested)
                    resumeUntil = 0f;
                else
                {
                    if (territorySurface == null)
                        RequestTerritory();
                    else if (laboratory.TryWorldMapTravel(resumeCheckpoint))
                        resumeUntil = 0f;
                    return;
                }
            }
            if (operation != null)
                return;
            exploration.RememberTerritory(PlayerOnDestination);
            float position = exploration.PlayerPosition.z;
            if (royalCrossing != null && !swamp.isLoaded && Time.unscaledTime >= retryAfter &&
                royalCrossing.ShouldPreload(exploration.PlayerPosition))
            {
                operation = SceneManager.LoadSceneAsync(royalCrossing.DestinationScene, LoadSceneMode.Additive);
                if (operation != null)
                    operation.completed += FinishSwampLoading;
                else
                    retryAfter = Time.unscaledTime + 2f;
                return;
            }
            if (position >= farShore - preloadDistance)
                RequestTerritory();
            else if (territory.isLoaded && position < farShore - unloadDistance
                && Time.unscaledTime >= retainForTravelUntil && !laboratory.HasCompanionBeyond(bridgeBarrier.transform.position.z))
                UnloadTerritory();
        }

        private void RequestTerritory()
        {
            if (operation != null || territory.isLoaded || Time.unscaledTime < retryAfter)
                return;
            try
            {
                operation = SceneManager.LoadSceneAsync(destinationScene, LoadSceneMode.Additive);
                if (operation == null)
                    throw new InvalidOperationException("No territory load operation.");
                operation.completed += FinishLoading;
            }
            catch (Exception exception)
            {
                retryAfter = Time.unscaledTime + 2f;
                Debug.LogError($"[Monster Digger] Could not load the abandoned cemetery. {exception.Message}", this);
            }
        }

        private void FinishLoading(AsyncOperation load)
        {
            operation = null;
            territory = SceneManager.GetSceneByPath(destinationScene);
            if (territory.isLoaded)
            {
                foreach (GameObject root in territory.GetRootGameObjects())
                    if (root.TryGetComponent(out territorySurface))
                        break;
            }
            if (territorySurface != null)
            {
                var wallet = laboratory.Sector.economy;
                var coins = wallet.GetComponent<CoinRewardFeedback>();
                if (occlusion != null) occlusion.AddScenery(territorySurface.transform, CanFadeCemeteryProp);
                foreach (var chest in territorySurface.GetComponentsInChildren<GuardedCemeteryChest>())
                    chest.Bind(exploration, wallet, coins);
                foreach (var mausoleum in territorySurface.GetComponentsInChildren<CemeteryMausoleum>())
                    mausoleum.Bind(laboratory, exploration);
                royalCrossing = territorySurface.GetComponentInChildren<CemeteryRoyalCrossing>();
                if (royalCrossing != null)
                    royalCrossing.Bind(this, exploration, laboratory);
                bridgeBarrier.enabled = false;
                NavigationRevision++;
                return;
            }

            retryAfter = Time.unscaledTime + 2f;
            Debug.LogError("[Monster Digger] The abandoned cemetery loaded without its ground collider.", this);
            if (territory.isLoaded) UnloadTerritory();
        }

        private bool CanFadeCemeteryProp(Transform mesh)
        {
            for (Transform node = mesh; node != territorySurface.transform && node != null; node = node.parent)
            {
                string label = node.name;
                if (label is "Entrance arch" or "Royal arch" or "West walls" or "East walls" or
                    "SkeletalWarriorStatue" or "TwistedDeadTree" or "hooded-angel-statue" ||
                    label.StartsWith("dead-tree-", System.StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        private void UnloadTerritory()
        {
            if (swamp.isLoaded)
            {
                UnloadSwamp();
                return;
            }
            bridgeBarrier.enabled = true;
            if (occlusion != null && territorySurface != null) occlusion.RemoveScenery(territorySurface.transform);
            royalCrossing = null;
            territorySurface = null;
            NavigationRevision++;
            operation = SceneManager.UnloadSceneAsync(territory);
            if (operation != null)
                operation.completed += FinishUnloading;
        }

        private void FinishUnloading(AsyncOperation unload)
        {
            operation = null;
            territory = default;
        }

        private void FinishSwampLoading(AsyncOperation load)
        {
            operation = null;
            swamp = SceneManager.GetSceneByPath(royalCrossing.DestinationScene);
            if (swamp.isLoaded)
            {
                foreach (GameObject root in swamp.GetRootGameObjects())
                    if (root.TryGetComponent(out MeshCollider surface) && royalCrossing.ConnectDestination(surface))
                    {
                        swampSurface = surface;
                        InvalidateNavigation();
                        return;
                    }
                UnloadSwamp();
            }
            retryAfter = Time.unscaledTime + 10f;
            Debug.LogError("[Monster Digger] The swamp loaded without a walkable arrival at the royal bridge.", this);
        }

        private void UnloadSwamp()
        {
            royalCrossing.CloseDestination();
            swampSurface = null;
            InvalidateNavigation();
            operation = SceneManager.UnloadSceneAsync(swamp);
            if (operation != null)
                operation.completed += FinishSwampUnloading;
        }

        private void FinishSwampUnloading(AsyncOperation unload)
        {
            operation = null;
            swamp = default;
        }

        private void OnDestroy()
        {
            if (operation == null) return;
            operation.completed -= FinishLoading;
            operation.completed -= FinishUnloading;
            operation.completed -= FinishSwampLoading;
            operation.completed -= FinishSwampUnloading;
        }
    }
}
