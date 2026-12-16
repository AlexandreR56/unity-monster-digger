using MonsterDigger.Creatures;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace MonsterDigger.Exploration
{
    [DisallowMultipleComponent]
    public sealed class CemeteryRoyalCrossing : MonoBehaviour
    {
        public const string ConnectionId = "zone02-to-zone03";
        public const string DestinationId = "putrid-swamp";
        private const string BossDrop = "encounter/skeleton-king";

        public enum Lock { SkeletonKing, Ruins, Pharaoh, Alpha }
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
            gate.Restore(HasKey);
            streaming.InvalidateNavigation();
        }

        private void OnCombatDropSaved(string id)
        {
            if (id == RequiredDrop && HasKey && gate.Blocker.activeSelf)
                openingDelay = .55f;
        }

        private void Update()
        {
            if (gate == null || Time.deltaTime <= 0f) return;
            if (requirement == Lock.Ruins && gate.Blocker.activeSelf && !gate.Playing && HasKey)
                gate.Begin();
            if (openingDelay >= 0f)
            {
                openingDelay -= Time.deltaTime;
                if (openingDelay <= 0f)
                {
                    openingDelay = -1f;
                    gate.Begin();
                }
            }

            if (!gate.Playing) return;
            bool blocked = gate.Blocker.activeSelf;
            gate.Tick(Time.deltaTime, laboratory.GateImpact);
            if (blocked != gate.Blocker.activeSelf)
                streaming.InvalidateNavigation();
        }

        private void OnDisable()
        {
            if (exploration == null) return;
            exploration.CombatDropSaved -= OnCombatDropSaved;
            exploration.ProgressReset -= RestoreProgress;
#if UNITY_EDITOR
            exploration.GateTestChanged -= RestoreProgress;
#endif
        }
    }
}
