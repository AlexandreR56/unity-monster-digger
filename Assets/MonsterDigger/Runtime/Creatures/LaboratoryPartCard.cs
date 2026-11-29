using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MonsterDigger.Creatures
{
    public sealed class LaboratoryPartCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private LaboratoryAssemblyUI owner;
        [SerializeField] private Image image;
        [SerializeField] private TMP_Text count;
        [SerializeField] private TMP_Text side;
        private BodyPartDefinition definition;
        private bool available;
        private Image frame;

        private void Awake() => frame = GetComponent<Image>();

        internal void Present(BodyPartDefinition part, int quantity, bool unlimited)
        {
            definition = part;
            available = unlimited || quantity > 0;
            image.sprite = part.Icon;
            image.color = available ? Color.white : new Color(.61f, .57f, .66f, .64f);
            frame.color = part.Rarity switch
            {
                PartRarity.Uncommon => new Color(.81f, 1f, .77f),
                PartRarity.Rare => new Color(.72f, .86f, 1f),
                PartRarity.Epic => new Color(.85f, .68f, 1f),
                _ => Color.white
            };
            count.text = unlimited ? (count.font.HasCharacter('∞', true) ? "∞" : "MAX") : quantity.ToString();
            side.text = part.Slot switch
            {
                AnatomicalSlot.LeftArm or AnatomicalSlot.LeftLeg => "L",
                AnatomicalSlot.RightArm or AnatomicalSlot.RightLeg => "R",
                _ => ""
            };
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (available && eventData.button == PointerEventData.InputButton.Left)
                owner.BeginDrag(definition, eventData.pointerId, eventData.position);
        }

        public void OnDrag(PointerEventData eventData) => owner.MoveDrag(eventData.pointerId, eventData.position);
        public void OnEndDrag(PointerEventData eventData) => owner.EndDrag(eventData.pointerId, eventData.position);
    }
}
