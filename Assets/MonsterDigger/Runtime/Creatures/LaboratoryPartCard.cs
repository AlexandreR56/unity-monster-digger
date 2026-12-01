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
        private BodyPartDefinition definition;
        private bool available;

        internal void Present(BodyPartDefinition part, int quantity, bool unlimited)
        {
            definition = part;
            available = unlimited || quantity > 0;
            image.sprite = part.Icon;
            image.color = available ? Color.white : new Color(.84f, .83f, .90f, .76f);
            count.transform.parent.gameObject.SetActive(available);
            count.text = unlimited ? (count.font.HasCharacter('∞', true) ? "∞" : "+") : $"x{quantity}";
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
