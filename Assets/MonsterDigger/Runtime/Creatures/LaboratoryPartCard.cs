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
        private UnityEngine.UI.Outline quality;

        internal void Present(BodyPartDefinition part, int quantity, bool unlimited)
        {
            definition = part;
            available = unlimited || quantity > 0;
            image.sprite = part.Icon;
            if (quality == null)
            {
                quality = image.GetComponent<UnityEngine.UI.Outline>() ?? image.gameObject.AddComponent<UnityEngine.UI.Outline>();
                quality.effectDistance = new Vector2(1.5f, -1.5f);
            }
            quality.enabled = available;
            quality.effectColor = part.RarityColor;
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
