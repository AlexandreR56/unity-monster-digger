using UnityEngine;

namespace MonsterDigger.Foundation
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class FoundationSafeArea : MonoBehaviour
    {
        private Rect lastArea;
        private Vector2 lastSize;
        private RectTransform layout;

        private void Awake() => layout = (RectTransform)transform;

        private void Update()
        {
            var area = Screen.safeArea;
            var size = new Vector2(Screen.width, Screen.height);
            if (size.x <= 0 || size.y <= 0 || (size == lastSize && area == lastArea)) return;
            layout.anchorMin = area.min / size;
            layout.anchorMax = area.max / size;
            lastArea = area;
            lastSize = size;
        }
    }
}
