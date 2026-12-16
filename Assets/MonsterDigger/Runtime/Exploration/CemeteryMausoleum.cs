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
        private bool ExitOpen => exploration.TestingGates || (!string.IsNullOrEmpty(encounterOverride) ? exploration.HasCombatDrop(encounterOverride) :
            pharaoh ? exploration.HasCombatDrop(Necropolis.Victory) : CemeteryRoyalCrossing.Unlocked(exploration));
        [SerializeField] private Transform focus;
        [SerializeField] private Transform approach;
        [SerializeField] private TMP_Text gateCaption;
        [SerializeField] private TMP_Text powerRecommendation;
        [SerializeField] private string lockedCaption = "Defeat the King";
        [SerializeField] private string futureCaption = "Swamp coming soon";
        [SerializeField, HideInInspector] private float triggerRadius;
        // Camera reveals now share one entry sequence across all four territories.
        private GravediggerExploration exploration;
        private bool exitOpen;

        internal void Bind(LaboratoryController lab, GravediggerExploration progress)
        {
            exploration = progress;
            if (powerRecommendation != null) powerRecommendation.gameObject.SetActive(false);
            exitOpen = ExitOpen;
            RefreshGateCaption();
        }

        private void LateUpdate()
        {
            if (exploration == null || exitOpen == ExitOpen) return;
            exitOpen = ExitOpen;
            RefreshGateCaption();
        }

        private void RefreshGateCaption()
        {
            if (gateCaption != null) gateCaption.text = exitOpen ? futureCaption : lockedCaption;
        }
    }
}
