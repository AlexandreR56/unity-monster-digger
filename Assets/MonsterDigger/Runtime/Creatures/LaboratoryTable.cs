using System.Collections;
using UnityEngine;

namespace MonsterDigger.Creatures
{
    public sealed class LaboratoryTable : MonoBehaviour
    {
        [SerializeField] private MonsterRigBinder rig;
        [SerializeField] private Transform[] targets;
        [SerializeField] private ParticleSystem snapSparks;
        [SerializeField] private AudioSource output;
        [SerializeField] private AudioClip attachment;
        [SerializeField] private AudioClip removal;
        private readonly BodyPartDefinition[] mounted = new BodyPartDefinition[BodyPartInventory.SlotCount];
        private Coroutine bounce;
        private Vector3 restingScale;

        public Transform Target(int slot) => targets[slot];

        private void Awake() => restingScale = rig.transform.localScale;

        internal void Refresh(BodyPartInventory inventory)
        {
            for (int slot = 0; slot < targets.Length; slot++)
            {
                BodyPartDefinition part = inventory.At(slot);
                if (mounted[slot] == part)
                    continue;
                rig.SetPart((AnatomicalSlot)slot, part);
                mounted[slot] = part;
            }
        }

        internal void PlayPlacementFeedback(int slot)
        {
            StopBounce();
            if (mounted[slot] == null)
            {
                output.PlayOneShot(removal, .38f);
                return;
            }
            output.PlayOneShot(attachment, .65f);
            snapSparks.transform.position = targets[slot].position;
            snapSparks.Emit(9);
            bounce = StartCoroutine(Bounce());
        }

        private IEnumerator Bounce()
        {
            for (float elapsed = 0; elapsed < .24f; elapsed += Time.deltaTime)
            {
                float progress = elapsed / .24f;
                rig.transform.localScale = restingScale * (1 + .045f * Mathf.Sin(progress * Mathf.PI * 2) * (1 - progress));
                yield return null;
            }
            rig.transform.localScale = restingScale;
            bounce = null;
        }

        private void StopBounce()
        {
            if (bounce != null)
                StopCoroutine(bounce);
            bounce = null;
            if (rig != null)
                rig.transform.localScale = restingScale;
        }

        private void OnDisable() => StopBounce();
    }
}
