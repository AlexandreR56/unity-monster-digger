using System;
using Brototo.Gameplay;
using MonsterDigger.Creatures;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace MonsterDigger.Exploration
{
    [DisallowMultipleComponent]
    public sealed partial class CemeteryTerritoryStreaming : MonoBehaviour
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
        private BridgePassage firstBridge;
        private MeshCollider territorySurface;
        private Scene swamp, desert;
        private CemeteryRoyalCrossing ruins, temple;
        private Necropolis necropolis;
        private SwampWater oasis;
        internal MeshCollider DesertSurface { get; private set; }
        internal MeshCollider RuinsBridge => ruins != null ? ruins.BridgeSurface : null;
        internal MeshCollider TempleBridge => temple != null ? temple.BridgeSurface : null;
        internal NavMeshLinkInstance LinkRuins(int type) => ruins != null ? ruins.LinkWhenOpen(type) : default;
        internal NavMeshLinkInstance LinkTemple(int type) => temple != null ? temple.LinkWhenOpen(type) : default;
        internal bool PlayerInNecropolis => DesertSurface != null && exploration.PlayerPosition.z >= ruins.Shore;
        private MeshCollider swampSurface;
        private SwampWater swampWater;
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
        internal SwampWater Water => PlayerInIgnis ? null : PlayerInForest ? forestWater : PlayerInNecropolis ? oasis : swampWater;
        internal bool Includes(Scene scene) => scene == gameObject.scene || scene == territory || scene == swamp || scene == desert || scene == forest || scene == ignis || scene == titanor;
        internal void InvalidateNavigation() => NavigationRevision++;
        internal bool PlayerOnDestination => territorySurface != null && exploration.PlayerPosition.z >= farShore;
        internal bool PlayerInSwamp => swampSurface != null && exploration.PlayerPosition.z >= royalCrossing.Shore;

        internal int NearbyEntrance(out float shore)
        {
            float z = exploration.PlayerPosition.z;
            if (TitanorSurface != null && z > DevilGate.Shore - 5f) { shore = DevilGate.Shore; return 7; }
            if (IgnisSurface != null && moonGate != null && z > moonGate.Shore - 5f) { shore = moonGate.Shore; return 6; }
            if (ForestSurface != null && temple != null && z > temple.Shore - 5f) { shore = temple.Shore; return 5; }
            if (DesertSurface != null && ruins != null && z > ruins.Shore - 5f) { shore = ruins.Shore; return 4; }
            if (swampSurface != null && royalCrossing != null && z > royalCrossing.Shore - 5f) { shore = royalCrossing.Shore; return 3; }
            shore = farShore;
            return territorySurface != null && z > farShore - 5f ? 2 : 0;
        }

        internal bool CanExcavateAt(Vector3 position)
        {
            // The authored deck has its own walk surface between the two earthen territories.
            if (Supports(RuinsBridge, position) || Supports(TempleBridge, position) || Supports(MoonBridge, position)) return false;
            if (Supports(TitanorSurface, position)) return true;
            if (Supports(IgnisSurface, position)) return ignisArea.CanDig(position);
            if (Supports(ForestSurface, position)) return forestArea.CanDig(position) && !forestWater.Contains(position);
            if (Supports(DesertSurface, position)) return necropolis.CanDig(position) && !oasis.Contains(position);
            if (Supports(permanentSurfaces[1], position) || Supports(RoyalBridgeSurface, position)) return false;
            return Supports(permanentSurfaces[0], position) || Supports(territorySurface, position) ||
                (Supports(swampSurface, position) && (swampWater == null || !swampWater.Contains(position)));
        }

        private static bool Supports(MeshCollider surface, Vector3 position) =>
            surface != null && surface.Raycast(new Ray(position + Vector3.up * 2f, Vector3.down), out _, 4f);

        internal void ResumeSavedTerritory()
        {
            TryGetComponent(out occlusion);
            progressReady = true;
            if (exploration.ResumeAbandonedCemetery)
                resumeUntil = Time.time + (exploration.ResumeIgnis ? 20f : exploration.ResumeForest ? 15f : exploration.ResumeNecropolis ? 10f : exploration.ResumeSwamp ? 6f : 3f);
        }

        internal bool ReadyForTravel(Vector3 destination)
        {
            if (destination.z < farShore) return true;
            if (!exploration.CanPassFirstGate) return false;
            retainForTravelUntil = Time.unscaledTime + 10f;
            if (territorySurface == null)
            {
                RequestTerritory();
                return false;
            }
            if (royalCrossing == null || destination.z < royalCrossing.Shore)
                return true;
            if (swampSurface != null)
            {
                if (ruins != null && destination.z < ruins.Shore) return true;
                if (DesertSurface != null)
                {
                    if (temple == null || destination.z < temple.Shore) return true;
                    if (ForestSurface != null)
                    {
                        if (moonGate == null || destination.z < moonGate.Shore) return true;
                        if (IgnisSurface != null)
                        {
                            if (destination.z < DevilGate.Shore || TitanorSurface != null) return true;
                            RequestTitanor();
                            return false;
                        }
                        RequestIgnis();
                        return false;
                    }
                    RequestForest();
                    return false;
                }
                RequestDesert();
                return false;
            }
            RequestSwamp();
            return false;
        }

        private void Update()
        {
            if (!progressReady || !exploration.CanPassFirstGate || Time.timeScale <= 0f)
                return;
            if (resumeUntil > 0f)
            {
                if (Time.time >= resumeUntil || laboratory.ExplorationMotor.IsMoveRequested)
                    resumeUntil = 0f;
                else
                {
                    if (exploration.ResumeForest)
                    {
                        if (ForestSurface == null || (exploration.ResumeTitanor && IgnisSurface == null)) { ReadyForTravel(new Vector3(0f, 0f, float.MaxValue)); return; }
                        Vector3 landing = exploration.ResumeTitanor ? TitanorArrival : exploration.ResumeIgnis ? IgnisArrival : ForestArrival;
                        if (ReadyForTravel(landing) && laboratory.TryWorldMapTravel(landing))
                            resumeUntil = 0f;
                        return;
                    }
                    Vector3 destination = exploration.ResumeNecropolis ? Necropolis.Arrival :
                        exploration.ResumeSwamp ? SwampWater.Arrival : resumeCheckpoint;
                    if (laboratory.TryWorldMapTravel(destination))
                        resumeUntil = 0f;
                    return;
                }
            }
            if (exploration.Suspended || !exploration.GateOpened)
                firstBridge = default;
            else if (firstBridge.Crossed(exploration.PlayerPosition, permanentSurfaces[1],
                laboratory.Sector.GatePosition.z, farShore))
                laboratory.OfferInterstitial("bridge/cemetery");
            if (operation != null)
                return;
            RememberTravelDestination();
            if (TickTitanor()) return;
            if (TickIgnis()) return;
            if (TickForest()) return;
            if (!forest.isLoaded && desert.isLoaded && ruins.CanUnloadDestination(exploration.PlayerPosition) &&
                Time.unscaledTime >= retainForTravelUntil && !laboratory.HasCompanionBeyond(ruins.Shore - 1f))
            {
                UnloadDesert();
                return;
            }
            if (!desert.isLoaded && ruins != null && ruins.ShouldPreload(exploration.PlayerPosition))
                RequestDesert();
            float position = exploration.PlayerPosition.z;
            if (!desert.isLoaded && swamp.isLoaded && royalCrossing.CanUnloadDestination(exploration.PlayerPosition) &&
                Time.unscaledTime >= retainForTravelUntil && !laboratory.HasCompanionBeyond(royalCrossing.Shore - 1f))
            {
                UnloadSwamp();
                return;
            }
            if (!swamp.isLoaded && royalCrossing != null && royalCrossing.ShouldPreload(exploration.PlayerPosition))
                RequestSwamp();
            if (position >= farShore - preloadDistance)
                RequestTerritory();
            else if (!desert.isLoaded && territory.isLoaded && position < farShore - unloadDistance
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
                laboratory.BindTreasures(territorySurface.gameObject);
                if (occlusion != null) occlusion.AddScenery(territorySurface.transform, CanFadeCemeteryProp);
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

        private void RequestSwamp()
        {
            if (operation != null || swamp.isLoaded || Time.unscaledTime < retryAfter ||
                royalCrossing == null || !royalCrossing.CanLoadDestination)
                return;
            try
            {
                operation = SceneManager.LoadSceneAsync(royalCrossing.DestinationScene, LoadSceneMode.Additive);
                if (operation == null)
                    throw new InvalidOperationException("No swamp load operation.");
                operation.completed += FinishSwampLoading;
            }
            catch (Exception exception)
            {
                retryAfter = Time.unscaledTime + 2f;
                Debug.LogError($"[Monster Digger] Could not load the swamp. {exception.Message}", this);
            }
        }

        private void FinishSwampLoading(AsyncOperation load)
        {
            operation = null;
            swamp = SceneManager.GetSceneByPath(royalCrossing.DestinationScene);
            if (swamp.isLoaded)
            {
                foreach (GameObject root in swamp.GetRootGameObjects())
                    if (root.TryGetComponent(out SwampWater water) &&
                        root.TryGetComponent(out MeshCollider surface) && royalCrossing.ConnectDestination(surface))
                    {
                        swampSurface = surface;
                        swampWater = water;
                        laboratory.BindSwamp(true);
                        laboratory.BindTreasures(root);
                        ruins = root.GetComponentInChildren<CemeteryRoyalCrossing>();
                        if (ruins != null) ruins.Bind(this, exploration, laboratory);
                        if (occlusion != null)
                            occlusion.AddScenery(root.transform, water.CanFade);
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
            if (occlusion != null && swampSurface != null)
                occlusion.RemoveScenery(swampSurface.transform);
            if (swampSurface != null) laboratory.BindSwamp(false);
            swampSurface = null;
            swampWater = null;
            ruins = null;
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

        private void RequestDesert()
        {
            if (operation != null || desert.isLoaded || Time.unscaledTime < retryAfter ||
                ruins == null || !ruins.CanLoadDestination) return;
            try
            {
                operation = SceneManager.LoadSceneAsync(ruins.DestinationScene, LoadSceneMode.Additive);
                if (operation == null) throw new InvalidOperationException("No Khepra load operation.");
                operation.completed += FinishDesertLoading;
            }
            catch (Exception exception)
            {
                retryAfter = Time.unscaledTime + 2f;
                Debug.LogError($"[Monster Digger] Could not load Khepra. {exception.Message}", this);
            }
        }

        private void FinishDesertLoading(AsyncOperation load)
        {
            operation = null;
            desert = SceneManager.GetSceneByPath(ruins.DestinationScene);
            if (desert.isLoaded)
            {
                foreach (var root in desert.GetRootGameObjects())
                {
                    if (!root.TryGetComponent(out Necropolis area) || !root.TryGetComponent(out SwampWater water) ||
                        !root.TryGetComponent(out MeshCollider surface) || !ruins.ConnectDestination(surface)) continue;
                    DesertSurface = surface;
                    necropolis = area;
                    oasis = water;
                    oasis.Sand = exploration;
                    root.GetComponentInChildren<CemeteryVoidParallax>().Bind(exploration.View.transform);
                    temple = root.GetComponentInChildren<CemeteryRoyalCrossing>();
                    temple.Bind(this, exploration, laboratory);
                    laboratory.BindNecropolis(area);
                    laboratory.BindTreasures(root);
                    root.GetComponentInChildren<CemeteryMausoleum>().Bind(laboratory, exploration);
                    if (occlusion != null) occlusion.AddScenery(root.transform, water.CanFade);
                    InvalidateNavigation();
                    return;
                }
                UnloadDesert();
            }
            retryAfter = Time.unscaledTime + 10f;
            Debug.LogError("[Monster Digger] Khepra has no connected landing.", this);
        }

        private void UnloadDesert()
        {
            ruins.CloseDestination();
            if (occlusion != null && DesertSurface != null) occlusion.RemoveScenery(DesertSurface.transform);
            laboratory.BindNecropolis(null);
            DesertSurface = null;
            temple = null;
            necropolis = null;
            oasis = null;
            InvalidateNavigation();
            operation = SceneManager.UnloadSceneAsync(desert);
            if (operation != null) operation.completed += FinishDesertUnloading;
        }

        private void FinishDesertUnloading(AsyncOperation unload)
        {
            operation = null;
            desert = default;
        }

        private void OnDestroy()
        {
            if (operation == null) return;
            operation.completed -= FinishDesertLoading;
            operation.completed -= FinishDesertUnloading;
            operation.completed -= FinishTitanorLoading;
            operation.completed -= FinishTitanorUnloading;
            operation.completed -= FinishIgnisLoading;
            operation.completed -= FinishIgnisUnloading;
            operation.completed -= FinishForestLoading;
            operation.completed -= FinishForestUnloading;
            operation.completed -= FinishLoading;
            operation.completed -= FinishUnloading;
            operation.completed -= FinishSwampLoading;
            operation.completed -= FinishSwampUnloading;
        }
    }
}
