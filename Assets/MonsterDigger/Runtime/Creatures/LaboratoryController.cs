using Brototo.Gameplay;
using Brototo.Movement;
using MonsterDigger.Exploration;
using UnityEngine;

namespace MonsterDigger.Creatures
{
    public sealed class LaboratoryController : MonoBehaviour
    {
        private enum Mode { Exploration, Settling, Entering, Assembly, Exiting }

        [SerializeField] private PlayerMovement player;
        [SerializeField] private PlayerCameraFollow follow;
        [SerializeField] private Camera view;
        [SerializeField] private Camera assemblyView;
        [SerializeField] private Transform entrance;
        [SerializeField] private GravediggerExploration exploration;
        [SerializeField] private ExplorationEffects explorationEffects;
        [SerializeField] private BackgroundPause pause;
        [SerializeField] private LaboratoryCanopy canopy;
        [SerializeField] private GameObject explorationHud;
        [SerializeField] private LaboratoryAssemblyUI assemblyUI;
        [SerializeField] private LaboratoryTable table;
        [SerializeField, Min(.25f)] private float entryRadius = 1.05f;
        [SerializeField, Min(.05f)] private float cameraDuration = .85f;

        private Mode mode;
        private bool armed = true;
        private float elapsed;
        private (Vector3 Position, Quaternion Rotation, float Fov) overhead;
        private Vector3 arrivalPosition, sidePosition;

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            switch (mode)
            {
                case Mode.Exploration:
                    Vector3 offset = player.transform.position - entrance.position;
                    offset.y = 0;
                    if (offset.sqrMagnitude > (entryRadius + .48f) * (entryRadius + .48f))
                        armed = true;
                    if (armed && offset.sqrMagnitude <= entryRadius * entryRadius && pause.CanOpenMenu && !exploration.IsDigging)
                    {
                        player.SetInputSuppressed(true);
                        exploration.SuspendForLaboratory(true);
                        exploration.DepositAtLaboratory();
                        mode = Mode.Settling;
                    }
                    break;
                case Mode.Settling:
                    if (player.Speed <= .06f)
                        BeginApproach();
                    break;
                case Mode.Entering:
                    MoveCamera(dt, isEntering: true);
                    break;
                case Mode.Assembly:
                    assemblyUI.ProjectSlots();
                    break;
                case Mode.Exiting:
                    MoveCamera(dt, isEntering: false);
                    break;
            }
        }

        private void BeginApproach()
        {
            overhead = (view.transform.position, view.transform.rotation, view.fieldOfView);
            arrivalPosition = player.transform.position;
            Vector3 right = assemblyView.transform.parent.right;
            float side = Vector3.Dot(arrivalPosition - table.transform.position, right) < 0 ? -1f : 1f;
            sidePosition = arrivalPosition + right * (side * 1.66f);
            follow.enabled = false;
            explorationEffects.enabled = false;
            canopy.SetAssemblyOpen(true);
            explorationHud.SetActive(false);
            table.gameObject.SetActive(true);
            assemblyUI.Show(view);
            elapsed = 0f;
            mode = Mode.Entering;
        }

        private void MoveCamera(float dt, bool isEntering)
        {
            elapsed += dt;
            float progress = Mathf.Clamp01(elapsed / cameraDuration);
            float blend = Mathf.SmoothStep(0f, 1f, isEntering ? progress : 1f - progress);
            player.transform.position = Vector3.Lerp(arrivalPosition, sidePosition, blend);
            table.SetLighting(blend);
            view.transform.SetPositionAndRotation(Vector3.Lerp(overhead.Position, assemblyView.transform.position, blend),
                Quaternion.Slerp(overhead.Rotation, assemblyView.transform.rotation, blend));
            view.fieldOfView = Mathf.Lerp(overhead.Fov, assemblyView.fieldOfView, blend);
            assemblyUI.Fade(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.28f, .95f, blend)),
                isEntering && progress >= 1);
            assemblyUI.ProjectSlots();
            if (progress < 1)
                return;
            if (isEntering)
                mode = Mode.Assembly;
            else
                ResumeExploration();
        }

        public void Leave()
        {
            if (mode != Mode.Assembly)
                return;
            assemblyUI.Fade(1f, false);
            elapsed = 0;
            mode = Mode.Exiting;
        }

        private void ResumeExploration()
        {
            if (mode != Mode.Settling)
            {
                player.RestorePose(arrivalPosition, player.transform.rotation);
                table.SetLighting(0);
                view.transform.SetPositionAndRotation(overhead.Position, overhead.Rotation);
                view.fieldOfView = overhead.Fov;
                follow.enabled = true;
                explorationEffects.enabled = true;
                canopy.SetAssemblyOpen(false);
                explorationHud.SetActive(true);
                assemblyUI.gameObject.SetActive(false);
                table.gameObject.SetActive(false);
            }
            armed = false;
            mode = Mode.Exploration;
            exploration.SuspendForLaboratory(false);
            player.SetInputSuppressed(false);
        }

        private void OnDisable()
        {
            if (Application.isPlaying && mode != Mode.Exploration && view != null && follow != null &&
                exploration != null && explorationEffects != null && player != null && canopy != null &&
                table != null && assemblyUI != null && explorationHud != null)
                ResumeExploration();
        }
    }
}
