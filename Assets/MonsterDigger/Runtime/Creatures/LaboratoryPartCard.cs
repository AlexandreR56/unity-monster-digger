using TMPro;
using static MonsterDigger.WorldMap.WorldMapUi;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MonsterDigger.Creatures
{
    public sealed class LaboratoryPartCard : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private LaboratoryAssemblyUI owner;
        [SerializeField] private Image image;
        [SerializeField] private TMP_Text count;
        private BodyPartDefinition definition;
        private bool available;
        private Image rim, background, otherLeg;

        private TMP_Text strength, vitality;

        internal void Layout(Sprite frame, float size, Sprite sword, Sprite heart, TMP_FontAsset font)
        {
            ((RectTransform)transform).sizeDelta = Vector2.one * size;
            rim = transform.Find("Carved anatomy frame").GetComponent<Image>();
            rim.sprite = frame;
            rim.type = Image.Type.Sliced;
            rim.rectTransform.sizeDelta = Vector2.zero;
            rim.rectTransform.anchoredPosition = Vector2.zero;
            background = MonsterDigger.WorldMap.WorldMapUi.Picture(rim.transform, "Inset", frame, Vector2.one * (size - 22));
            background.type = Image.Type.Sliced;
            background.preserveAspect = false;
            image.rectTransform.sizeDelta = Vector2.one * (size - 24);
            image.rectTransform.anchoredPosition = Vector2.zero;
            OutlinePart(image);
            var badge = (RectTransform)count.transform.parent;
            badge.localScale = Vector3.one * 1.04f;
            count.color = Color.black;
            count.enableVertexGradient = false;
            count.rectTransform.sizeDelta = new Vector2(90,56);
            count.fontSizeMin = 29;
            count.fontSizeMax = 49;
            badge.anchoredPosition = new Vector2(size*.29f, -size*.35f);
            strength = Stat(frame, size, sword, font, "Part power", -1);
            vitality = Stat(frame, size, heart, font, "Part health", 1);
        }

        private TMP_Text Stat(Sprite frame, float size, Sprite icon, TMP_FontAsset font, string title, int side)
        {
            var plate = Picture(transform, title, frame, new Vector2(88, 49), new Vector2(side*size*.245f, size*.34f));
            plate.type = Image.Type.Sliced;
            plate.preserveAspect = false;
            plate.color = new Color32(41, 28, 48, 240);
            PowerIcon(plate.transform, icon, 40, Vector2.left * 21);
            var value = Label(plate.transform, font, "", 34, new Vector2(49, 48), Vector2.right * 17);
            value.color = Gold;
            OutlineProgress(value);
            return value;
        }

        internal bool Available => available;
        internal BodyPartDefinition Part => definition;

        internal void Present(BodyPartDefinition part, int quantity, bool unlimited)
        {
            definition = part;
            available = unlimited || quantity > 0;
            strength.transform.parent.gameObject.SetActive(available);
            vitality.transform.parent.gameObject.SetActive(available);
            if (available)
            {
                strength.SetText("{0}", part.Power);
                vitality.SetText("{0}", part.Health);
            }
            image.sprite = part.Icon;
            PositionLeg(part);
            rim.color = available ? part.RarityColor : new Color(.41f,.34f,.49f);
            background.color = available ? new Color32(248,248,248,255) : new Color32(66,50,80,255);
            image.color = available ? Color.white : new Color(.75f,.74f,.79f,.46f);
            count.transform.parent.gameObject.SetActive(unlimited || quantity > 1);
            count.text = unlimited ? (count.font.HasCharacter('∞', true) ? "∞" : "+") : $"x{quantity}";
        }

        private void PositionLeg(BodyPartDefinition part)
        {
            bool leg = available && part.Slot is (AnatomicalSlot.LeftLeg or AnatomicalSlot.RightLeg);
            if (otherLeg != null) otherLeg.gameObject.SetActive(leg);
            var rect = image.rectTransform;
            if (!leg)
            {
                rect.anchoredPosition = Vector2.zero;
                rect.localScale = Vector3.one;
                return;
            }

            // Match the front-facing body on the table. The creature's left is on screen right.
            if (otherLeg == null)
            {
                otherLeg = Picture(rect.parent, "Opposite leg", part.Icon, rect.sizeDelta);
                otherLeg.transform.SetSiblingIndex(rect.GetSiblingIndex());
                // Composite through the sprite alpha over the light inset, without a stencil mask.
                otherLeg.color = new Color(0f, 0f, .08f, .21f);
            }
            float side = part.Slot == AnatomicalSlot.LeftLeg ? 1f : -1f;
            rect.anchoredPosition = Vector2.right * (side * rect.sizeDelta.x * .195f);
            rect.localScale = Vector3.one * .94f;
            otherLeg.sprite = part.Icon;
            otherLeg.rectTransform.anchoredPosition = -rect.anchoredPosition;
            otherLeg.rectTransform.localScale = new Vector3(-.94f, .94f, 1f);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (available && !eventData.dragging && eventData.button == PointerEventData.InputButton.Left)
                owner.Tap(definition);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            // Dropping back onto the card cancels the gesture, even on touch screens.
            eventData.eligibleForClick = false;
            if (available && eventData.button == PointerEventData.InputButton.Left)
                owner.BeginDrag(definition, eventData.pointerId, eventData.position);
        }

        public void OnDrag(PointerEventData eventData) => owner.MoveDrag(eventData.pointerId, eventData.position);
        public void OnEndDrag(PointerEventData eventData) => owner.EndDrag(eventData.pointerId, eventData.position);
    }
}
