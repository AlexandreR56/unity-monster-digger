using System.Collections.Generic;
using Brototo.Movement;
using UnityEngine;
using UnityEngine.AI;

namespace MonsterDigger.Exploration
{
    [DisallowMultipleComponent]
    public sealed class CemeteryTapMovement : MonoBehaviour
    {
        private const float MarkerDuration = .48f;
        private const int RingSegments = 32;
        private const int Walkable = 0;
        private const int NotWalkable = 1;

        [SerializeField] private PlayerMovement player;
        [SerializeField] private FloatingJoystick joystick;
        [SerializeField] private Terrain ground;
        [SerializeField] private MerchantShop merchant;
        [SerializeField] private LegendaryDigOffer legendaryDig;
        [SerializeField] private CemeteryTerritoryStreaming territoryStreaming;
        [SerializeField] private Collider[] gateBlockers;
        [SerializeField] private ExplorationEffects effects;
        [SerializeField] private Material markerMaterial;

        private readonly List<NavMeshBuildSource> sources = new();
        private readonly List<NavMeshBuildMarkup> markups = new();
        private NavMeshPath path;
        private NavMeshQueryFilter filter;
        private NavMeshBuildSettings settings;
        private NavMeshData navigation;
        private NavMeshDataInstance instance;
        private NavMeshLinkInstance royalGateLink, ruinsLink, templeLink, moonLink, infernalLink;
        private AsyncOperation bake;
        private int bakedGates = -1;
        private int bakedTerritories = -1;
        private Bounds bounds;
        private Plane surface;
        private GravediggerExploration exploration;
        private (Vector3 point, float radius)? pendingDestination;
        private bool approachingLegendaryDig;
        private LineRenderer marker;
        private Vector3 markerPosition;
        private float markerAge;
        private bool markerAccepted;

        private void Awake()
        {
            exploration = GetComponent<GravediggerExploration>();
            Vector3 floor = ground.GetPosition();
            Vector3 size = ground.terrainData.size;
            bounds = new Bounds(floor + new Vector3(size.x / 2f, 1f, size.z / 2f),
                new Vector3(size.x, 6f, size.z));
            surface = new Plane(Vector3.up, floor);

            var capsule = player.GetComponent<CharacterController>();
            settings = NavMesh.GetSettingsByIndex(0);
            settings.agentRadius = capsule.radius + capsule.skinWidth + .06f;
            settings.agentHeight = capsule.height;
            settings.agentClimb = 0f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = .1f;
            settings.maxJobWorkers = 2;
            filter = new NavMeshQueryFilter { agentTypeID = settings.agentTypeID, areaMask = 1 << Walkable };
            path = new NavMeshPath();

            marker = gameObject.AddComponent<LineRenderer>();
            marker.sharedMaterial = markerMaterial;
            marker.useWorldSpace = true;
            marker.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            marker.receiveShadows = false;
            marker.enabled = false;
        }

        private void OnEnable() => joystick.Tapped += OnTap;
        private void Start() => PrepareNavigation();

        private void OnDisable()
        {
            joystick.Tapped -= OnTap;
            player.CancelRoute();
            ClearFeedback();
            if (instance.valid) instance.Remove();
            if (NavMesh.IsLinkValid(royalGateLink)) NavMesh.RemoveLink(royalGateLink);
            if (NavMesh.IsLinkValid(ruinsLink)) NavMesh.RemoveLink(ruinsLink);
            if (NavMesh.IsLinkValid(moonLink)) NavMesh.RemoveLink(moonLink);
            if (NavMesh.IsLinkValid(infernalLink)) NavMesh.RemoveLink(infernalLink);
            if (NavMesh.IsLinkValid(templeLink)) NavMesh.RemoveLink(templeLink);
        }

        private void OnDestroy()
        {
            if (navigation != null)
            {
                if (bake != null && !bake.isDone) NavMeshBuilder.Cancel(navigation);
                Destroy(navigation);
            }
            if (marker != null) Destroy(marker);
        }

        private void Update()
        {
            if (!player.AcceptsDestination || joystick.HasPointer)
                approachingLegendaryDig = false;
            if (!player.AcceptsDestination || joystick.HasPointer || player.IsMoveRequested)
                pendingDestination = null;
            if (bake != null || pendingDestination.HasValue)
            {
                if (PrepareNavigation() && pendingDestination is { } target)
                {
                    pendingDestination = null;
                    MoveTo(target.point, target.radius);
                }
            }

            if (!player.AcceptsDestination || joystick.IsDragging)
                HideMarker();
            if (!marker.enabled) return;
            markerAge += Time.deltaTime;
            if (markerAge >= MarkerDuration)
                HideMarker();
            else
                DrawMarker();
        }

        private void LateUpdate()
        {
            if (!approachingLegendaryDig || pendingDestination.HasValue || player.HasRoute) return;
            if (player.IsMoveRequested)
            {
                approachingLegendaryDig = false;
                return;
            }
            if (player.Speed > .09f) return;
            approachingLegendaryDig = false;
            legendaryDig.DigAtArrival();
        }

        private void OnTap(Vector2 _, Vector2 released)
        {
            if (!player.AcceptsDestination) return;
            player.CancelRoute();
            ClearFeedback();
            // Project the release against the current camera so the marker matches the visible ground.
            Ray ray = effects.View.ScreenPointToRay(released);
            Vector3 target;
            float radius = .38f;
            if (legendaryDig != null && legendaryDig.Contains(ray))
            {
                if (!legendaryDig.TryGetApproach(out var digApproach)) return;
                approachingLegendaryDig = true;
                if (!digApproach.HasValue) return;
                target = digApproach.Value;
            }
            else if (merchant != null && merchant.TryHandleTap(ray, out var approach))
            {
                if (!approach.HasValue) return;
                target = approach.Value;
            }
            else if (exploration != null && exploration.TryTargetCombatDrop(ray, out target))
            {
                // Aim below the floating part and leave room for the motor's stopping tolerance.
                radius = GravediggerExploration.CombatPickupRange - .1f;
            }
            else
            {
                if (!surface.Raycast(ray, out float distance)) return;
                target = ray.GetPoint(distance);
            }
            if (PrepareNavigation())
                MoveTo(target, radius);
            else
                pendingDestination = (target, radius);
        }

        internal bool EnsureNavigationReady() => isActiveAndEnabled && PrepareNavigation();

        internal bool TrySampleWalkable(Vector3 point, float radius, out Vector3 position)
        {
            if (instance.valid && NavMesh.SamplePosition(point, out var hit, radius, filter))
            {
                position = hit.position;
                return true;
            }
            position = point;
            return false;
        }

        internal bool HasWalkableSegment(Vector3 start, Vector3 end) =>
            instance.valid && !NavMesh.Raycast(start, end, out _, filter);

        private bool PrepareNavigation()
        {
            if (bake != null && !bake.isDone)
                return false;
            bake = null;
            // The same colliders that block the player also close paths until the gates open.
            int closed = 0;
            for (int i = 0; i < gateBlockers.Length; i++)
                if (gateBlockers[i].enabled && gateBlockers[i].gameObject.activeInHierarchy)
                    closed |= 1 << i;
            int territories = territoryStreaming != null ? territoryStreaming.NavigationRevision : 0;
            if (closed == bakedGates && territories == bakedTerritories)
            {
                if (!instance.valid)
                {
                    instance = NavMesh.AddNavMeshData(navigation);
                    if (territoryStreaming != null)
                    {
                        royalGateLink = territoryStreaming.LinkRoyalGate(settings.agentTypeID);
                        ruinsLink = territoryStreaming.LinkRuins(settings.agentTypeID);
                        moonLink = territoryStreaming.LinkMoon(settings.agentTypeID);
                        infernalLink = territoryStreaming.LinkInfernalExit(settings.agentTypeID);
                        templeLink = territoryStreaming.LinkTemple(settings.agentTypeID);
                    }
                }
                return true;
            }

            if (instance.valid) instance.Remove();
            if (NavMesh.IsLinkValid(royalGateLink)) NavMesh.RemoveLink(royalGateLink);
            if (NavMesh.IsLinkValid(ruinsLink)) NavMesh.RemoveLink(ruinsLink);
            if (NavMesh.IsLinkValid(moonLink)) NavMesh.RemoveLink(moonLink);
            if (NavMesh.IsLinkValid(infernalLink)) NavMesh.RemoveLink(infernalLink);
            if (NavMesh.IsLinkValid(templeLink)) NavMesh.RemoveLink(templeLink);
            Bounds bakeBounds = bounds;
            if (territoryStreaming != null)
                foreach (MeshCollider floor in new[] { territoryStreaming.TerritorySurface,
                    territoryStreaming.RoyalBridgeSurface, territoryStreaming.SwampSurface,
                    territoryStreaming.RuinsBridge, territoryStreaming.DesertSurface, territoryStreaming.TempleBridge,
                    territoryStreaming.ForestSurface, territoryStreaming.MoonBridge,
                    territoryStreaming.IgnisSurface, territoryStreaming.TitanorSurface, territoryStreaming.InfernalExit })
                    if (floor != null) bakeBounds.Encapsulate(floor.bounds);
            NavMeshBuilder.CollectSources(bakeBounds, Physics.DefaultRaycastLayers, NavMeshCollectGeometry.PhysicsColliders,
                NotWalkable, markups, sources);
            sources.RemoveAll(source => source.component is not Collider collider || collider.isTrigger
                || !collider.enabled || !collider.gameObject.activeInHierarchy
                || collider.attachedRigidbody != null || collider.transform.IsChildOf(player.transform)
                || !(territoryStreaming != null ? territoryStreaming.Includes(collider.gameObject.scene)
                    : collider.gameObject.scene == gameObject.scene));
            if (territoryStreaming != null)
            {
                foreach (MeshCollider surfaceCollider in territoryStreaming.PermanentSurfaces)
                    AddSurface(surfaceCollider);
                if (territoryStreaming.TerritorySurface != null)
                    AddSurface(territoryStreaming.TerritorySurface);
                if (territoryStreaming.RoyalBridgeSurface != null)
                    AddSurface(territoryStreaming.RoyalBridgeSurface);
                if (territoryStreaming.SwampSurface != null)
                    AddSurface(territoryStreaming.SwampSurface);
                if (territoryStreaming.RuinsBridge != null) AddSurface(territoryStreaming.RuinsBridge);
                if (territoryStreaming.DesertSurface != null) AddSurface(territoryStreaming.DesertSurface);
                if (territoryStreaming.TempleBridge != null) AddSurface(territoryStreaming.TempleBridge);
                if (territoryStreaming.MoonBridge != null) AddSurface(territoryStreaming.MoonBridge);
                if (territoryStreaming.ForestSurface != null) AddSurface(territoryStreaming.ForestSurface);
                if (territoryStreaming.IgnisSurface != null)
                {
                    AddSurface(territoryStreaming.IgnisSurface);
                    if (territoryStreaming.TitanorSurface != null) AddSurface(territoryStreaming.TitanorSurface);
                    AddSurface(territoryStreaming.InfernalExit);
                    // Bake the decks once. Local carving blocks each gap until its last block settles.
                    foreach (var bridge in territoryStreaming.IgnisBridges)
                    {
                        sources.RemoveAll(source => source.component == bridge.barrier);
                        AddSurface(bridge.deck);
                    }
                }
            }
            else
            {
                Vector3 floorCenter = bounds.center - Vector3.up;
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box,
                    transform = Matrix4x4.Translate(floorCenter - Vector3.up * .25f),
                    size = new Vector3(bounds.size.x, .5f, bounds.size.z),
                    area = Walkable
                });
            }
            navigation ??= new NavMeshData(settings.agentTypeID);
            bakedGates = closed;
            bakedTerritories = territories;
            bake = NavMeshBuilder.UpdateNavMeshDataAsync(navigation, settings, sources, bakeBounds);
            return false;
        }

        private void AddSurface(MeshCollider collider)
        {
            sources.RemoveAll(source => source.component == collider);
            sources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Mesh,
                sourceObject = collider.sharedMesh,
                transform = collider.transform.localToWorldMatrix,
                area = Walkable
            });
        }

        private void MoveTo(Vector3 target, float radius)
        {
            bool reachable = NavMesh.SamplePosition(target, out NavMeshHit end, radius, filter)
                && NavMesh.SamplePosition(player.transform.position, out NavMeshHit start, .65f, filter)
                && NavMesh.CalculatePath(start.position, end.position, filter, path)
                && path.status == NavMeshPathStatus.PathComplete;
            if (reachable)
            {
                player.FollowRoute(path.corners);
                target = surface.ClosestPointOnPlane(end.position);
                effects.ConfirmDestination();
            }
            else
                approachingLegendaryDig = false;
            markerPosition = target + Vector3.up * .045f;
            markerAccepted = reachable;
            markerAge = 0f;
            marker.enabled = true;
            DrawMarker();
        }

        private void DrawMarker()
        {
            float t = markerAge / MarkerDuration;
            Color color = markerAccepted ? new Color(1f, .8f, .34f) : new Color(1f, .34f, .28f);
            color.a = 1f - Mathf.SmoothStep(0f, 1f, t);
            marker.startColor = marker.endColor = color;
            marker.startWidth = marker.endWidth = .055f;
            float radius = Mathf.Lerp(.21f, .36f, t);
            marker.loop = markerAccepted;
            if (markerAccepted)
            {
                marker.positionCount = RingSegments;
                for (int i = 0; i < RingSegments; i++)
                {
                    float angle = 2f * Mathf.PI * i / RingSegments;
                    marker.SetPosition(i, markerPosition + radius * new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)));
                }
            }
            else
            {
                Vector3 diagonal = new Vector3(radius, 0f, radius);
                Vector3 cross = new Vector3(radius, 0f, -radius);
                marker.positionCount = 5;
                marker.SetPosition(0, markerPosition - diagonal);
                marker.SetPosition(1, markerPosition + diagonal);
                marker.SetPosition(2, markerPosition);
                marker.SetPosition(3, markerPosition - cross);
                marker.SetPosition(4, markerPosition + cross);
            }
        }

        private void ClearFeedback()
        {
            pendingDestination = null;
            approachingLegendaryDig = false;
            HideMarker();
        }

        private void HideMarker()
        {
            if (marker != null) marker.enabled = false;
        }

        private void OnApplicationPause(bool paused) { if (paused) ClearFeedback(); }
        private void OnApplicationFocus(bool focused) { if (!focused) ClearFeedback(); }
    }
}
