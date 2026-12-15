using UnityEngine;

namespace MonsterDigger.Exploration
{
    [DisallowMultipleComponent]
    public sealed class CemeteryVoidParallax : MonoBehaviour
    {
        [SerializeField] private Transform view;
        [SerializeField] private Transform clouds;
        [SerializeField] private Transform mist;
        [SerializeField] private Transform abyss;
        [SerializeField, Range(0f, .5f)] private float abyssMotion = .10f;
        [SerializeField, Range(0f, .5f)] private float cloudMotion = .25f;
        [SerializeField, Range(0f, .5f)] private float mistMotion = .45f;
        private Vector3 abyssOrigin;
        private Vector3 cloudOrigin;
        private Vector3 mistOrigin;

        internal void Bind(Transform cameraTransform) => view = cameraTransform;

        private void Awake()
        {
            cloudOrigin = clouds.localPosition;
            mistOrigin = mist.localPosition;
            if (abyss != null) abyssOrigin = abyss.localPosition;
        }

        private void LateUpdate()
        {
            if (view == null) return;
            Vector3 offset = view.position - transform.position;
            offset.y = 0f;
            clouds.localPosition = cloudOrigin + offset * cloudMotion;
            mist.localPosition = mistOrigin + offset * mistMotion;
            if (abyss != null) abyss.localPosition = abyssOrigin + offset * abyssMotion;
        }
    }
}
