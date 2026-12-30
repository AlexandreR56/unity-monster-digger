using MonsterDigger.Creatures;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace MonsterDigger.Exploration
{
    // The five bridges run along world Z. Their navigation meshes overlap the banks.
    internal struct BridgePassage
    {
        private Vector3 previousFoot;
        private int bank;

        internal bool Crossed(Vector3 foot, MeshCollider deck, float gateZ, float shoreZ)
        {
            Vector3 step = foot - previousFoot;
            previousFoot = foot;
            if (foot.z < gateZ || foot.z > shoreZ ||
                !deck.Raycast(new Ray(foot + Vector3.up, Vector3.down), out _, 2f))
            {
                bank = 0;
                return false;
            }

            // Ignore jumps and require both ends, including the stop before the last shore.
            if (step.sqrMagnitude >= 4f) bank = 0;
            int side = foot.z <= gateZ + 1f ? -1 : foot.z >= shoreZ - 1f ? 1 : 0;
            if (side == 0 || side == bank) return false;
            bool crossed = bank != 0;
            bank = side;
            return crossed;
        }
    }

    [DisallowMultipleComponent]
    public sealed class CemeteryRoyalCrossing : MonoBehaviour
    {
        public const string ConnectionId = "zone02-to-zone03";
        public const string DestinationId = "putrid-swamp";
        private const string BossDrop = "encounter/skeleton-king";

        public enum Lock { SkeletonKing, Ruins, Pharaoh, Alpha, Devil }
        [SerializeField] private Lock requirement;
        [SerializeField] private Transform royalGate;
        [SerializeField] private MeshCollider bridgeSurface;
        [SerializeField] private GameObject provisionalStop;
        [SerializeField] private Transform preloadAnchor;
        [SerializeField] private Transform arrivalAnchor;
        [SerializeField] private Transform returnAnchor;
        [SerializeField] private string destinationScene;
        [SerializeField, Min(1f)] private float preloadDistance = 11f;

        private CemeteryTerritoryStreaming streaming;
        private GravediggerExploration exploration;
        private LaboratoryController laboratory;
        private SectorGate gate;
        private float openingDelay = -1f;
        private bool destinationInBuild;
        private BridgePassage passage;
        private string bridgePlacement;

        internal MeshCollider BridgeSurface => bridgeSurface;
        internal string DestinationScene => destinationScene;
        internal float Shore => arrivalAnchor.position.z;
        internal Vector3 ArrivalPosition => arrivalAnchor.position;
        internal bool CanLoadDestination => destinationInBuild && HasKey;
        private bool HasKey => exploration.TestingGates || requirement switch
        {
            Lock.Ruins => exploration.KnowsMapPoint(Necropolis.Ruins) && Unlocked(exploration),
            _ => exploration.HasCombatDrop(RequiredDrop)
        };
        private string RequiredDrop => requirement switch
        {
            Lock.Ruins => "encounter/murka-frankenstein",
            Lock.Devil => InfernalLands.Victory,
            Lock.Alpha => WolfForest.Victory,
            Lock.Pharaoh => Necropolis.Victory,
            _ => BossDrop
        };
        internal bool CanUnloadDestination(Vector3 player) => player.z < preloadAnchor.position.z - preloadDistance - 4f;
        internal static bool Unlocked(GravediggerExploration progress) => progress.HasCombatDrop(BossDrop);

        internal NavMeshLinkInstance LinkWhenOpen(int agentTypeId) =>
            gate != null && !gate.Blocker.activeSelf ? LinkPortal(royalGate, agentTypeId) : default;

        public static NavMeshLinkInstance LinkPortal(Transform portal, int agentTypeId)
        {
            // The voxel bake can split at the shore edge. Both endpoints sit on the continuous physical walk surface.
            Vector3 center = portal.Find("Gate Collision").position;
            return NavMesh.AddLink(new NavMeshLinkData
            {
                startPosition = center - portal.forward * 1.02f,
                endPosition = center + portal.forward * .97f,
                width = 1.32f,
                bidirectional = true,
                agentTypeID = agentTypeId,
                area = 0,
                costModifier = -1f
            });
        }

        internal void Bind(CemeteryTerritoryStreaming owner, GravediggerExploration progress, LaboratoryController lab)
        {
            streaming = owner;
            exploration = progress;
            laboratory = lab;
            destinationInBuild = !string.IsNullOrEmpty(destinationScene) &&
                SceneUtility.GetBuildIndexByScenePath(destinationScene) >= 0;
            gate = new SectorGate(royalGate, returnAnchor.position);
            RestoreProgress();
            exploration.CombatDropSaved += OnCombatDropSaved;
            exploration.ProgressReset += RestoreProgress;
#if UNITY_EDITOR
            exploration.GateTestChanged += RestoreProgress;
#endif
        }

        internal bool ShouldPreload(Vector3 position)
        {
            if (gate.Blocker.activeSelf || !CanLoadDestination)
                return false;
            return (position - preloadAnchor.position).sqrMagnitude <= preloadDistance * preloadDistance;
        }

        internal bool ConnectDestination(MeshCollider surface)
        {
            // Keep the stop in place until the incoming floor meets the bridge at its final seam.
            for (int i = -1; i <= 1; i++)
            {
                Vector3 sample = arrivalAnchor.position + arrivalAnchor.right * (i * 1.35f);
                if (!surface.Raycast(new Ray(sample + Vector3.up, Vector3.down), out var hit, 2f) ||
                    Mathf.Abs(hit.point.y - sample.y) > .05f)
                    return false;
            }
            provisionalStop.SetActive(false);
            return true;
        }

        internal void CloseDestination() => provisionalStop.SetActive(true);

        private void RestoreProgress()
        {
            openingDelay = -1f;
            bridgePlacement = "bridge/" + RequiredDrop;
            passage = default;
            laboratory.CancelGateReveal(gate);
            // Old saves may already know the ruins, or have won before reaching the discovery radius.
            if (requirement == Lock.Ruins && exploration.HasCombatDrop(RequiredDrop))
                exploration.LearnMapPoint(Necropolis.Ruins);
            gate.Restore(HasKey);
            streaming.InvalidateNavigation();
        }

        private void OnCombatDropSaved(string id)
        {
            if (id != RequiredDrop || !gate.Blocker.activeSelf) return;
            if (requirement == Lock.Ruins) exploration.LearnMapPoint(Necropolis.Ruins);
            if (HasKey) openingDelay = 2.2f;
        }

        private void Update()
        {
            if (gate == null || Time.deltaTime <= 0f) return;
            if (gate.Blocker.activeSelf || exploration.Suspended)
                passage = default;
            else if (passage.Crossed(exploration.PlayerPosition, bridgeSurface, gate.Position.z, Shore) &&
                exploration.HasCombatDrop(RequiredDrop))
                laboratory.OfferInterstitial(bridgePlacement);
            if (openingDelay < 0f) return;
            openingDelay = Mathf.Max(0f, openingDelay - Time.deltaTime);
            if (openingDelay == 0f && laboratory.TryRevealGate(gate))
                openingDelay = -1f;
        }

        private void OnDisable()
        {
            if (laboratory != null) laboratory.CancelGateReveal(gate);
            if (exploration == null) return;
            exploration.CombatDropSaved -= OnCombatDropSaved;
            exploration.ProgressReset -= RestoreProgress;
#if UNITY_EDITOR
            exploration.GateTestChanged -= RestoreProgress;
#endif
        }
    }
}
