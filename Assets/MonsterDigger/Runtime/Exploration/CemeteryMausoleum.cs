using Brototo.Movement;
using MonsterDigger.Creatures;
using TMPro;
using UnityEngine;

namespace MonsterDigger.Exploration
{
    [DisallowMultipleComponent]
    public sealed class CemeteryMausoleum : MonoBehaviour
    {
        [SerializeField] private bool pharaoh;
        [SerializeField] private string encounterOverride;
        private bool HasVictory => !string.IsNullOrEmpty(encounterOverride) ? exploration.HasCombatDrop(encounterOverride) :
            pharaoh ? exploration.HasCombatDrop(Necropolis.Victory) : CemeteryRoyalCrossing.Unlocked(exploration);
        private string RevealId => pharaoh ? "reveal/zone04/temple" : "reveal/zone02/mausoleum";
        [SerializeField] private Transform focus;
        [SerializeField] private Transform approach;
        [SerializeField] private TMP_Text gateCaption;
        [SerializeField] private TMP_Text powerRecommendation;
        [SerializeField] private string lockedCaption = "Defeat the King";
        [SerializeField] private string futureCaption = "Swamp coming soon";
        [SerializeField, Min(.5f)] private float triggerRadius = 4f;
        [SerializeField, Min(.4f)] private float revealDuration = 2.45f;
        private LaboratoryController laboratory;
        private GravediggerExploration exploration;
        private PlayerMovement player;
        private PlayerCameraFollow follow;
        private Camera view;
        private Vector3 rest, offset;
        private float time, retry, restFieldOfView;
        private bool movingCamera, bossDefeated;

        internal void Bind(LaboratoryController lab, GravediggerExploration progress)
        {
            laboratory = lab;
            exploration = progress;
            player = lab.ExplorationMotor;
            follow = lab.ExplorationFollow;
            view = follow.GetComponent<Camera>();
            bossDefeated = HasVictory;
            RefreshGateCaption();
        }

        private void LateUpdate()
        {
            if (exploration == null || Time.deltaTime <= 0f) return;
            bool defeated = HasVictory;
            if (defeated != bossDefeated)
            {
                bossDefeated = defeated;
                RefreshGateCaption();
            }
            bool busy = !laboratory.CanTravelFromMap || player.IsMoveRequested || player.Speed > .20f;
            if (movingCamera)
            {
                if (busy)
                {
                    Finish();
                    retry = Time.time + 1f;
                    return;
                }
                time += Time.deltaTime;
                float phase = time / revealDuration;
                float inOut = Mathf.SmoothStep(0f, 1f, phase / .30f)
                    * Mathf.SmoothStep(0f, 1f, (1f - phase) / .31f);
                follow.transform.position = rest + (offset + Vector3.up * 1.7f) * inOut;
                view.fieldOfView = restFieldOfView + 10f * inOut;
                if (phase >= .45f && !exploration.KnowsMapPoint(RevealId))
                    exploration.LearnMapPoint(RevealId);
                if (phase >= 1f) Finish();
                return;
            }
            Vector3 delta = exploration.PlayerPosition - approach.position;
            delta.y = 0f;
            if (powerRecommendation != null)
                powerRecommendation.gameObject.SetActive(!bossDefeated && delta.sqrMagnitude < 49f &&
                    laboratory.CanTravelFromMap);
            if (focus == null || busy || Time.time < retry || !follow.enabled || delta.sqrMagnitude > triggerRadius * triggerRadius ||
                exploration.KnowsMapPoint(RevealId)) return;
            rest = follow.transform.position;
            offset = Vector3.ProjectOnPlane(focus.position - exploration.PlayerPosition, Vector3.up);
            restFieldOfView = view.fieldOfView;
            time = 0f;
            movingCamera = true;
            follow.enabled = false;
            exploration.PlayMapReveal();
        }

        private void OnDisable()
        {
            if (movingCamera && follow != null) Finish();
        }

        private void Finish()
        {
            movingCamera = false;
            view.fieldOfView = restFieldOfView;
            follow.enabled = true;
            follow.SnapToTarget();
        }

        private void RefreshGateCaption()
        {
            if (gateCaption != null) gateCaption.text = bossDefeated ? futureCaption : lockedCaption;
        }
    }
}
