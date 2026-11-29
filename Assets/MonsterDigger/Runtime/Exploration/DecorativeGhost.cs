using UnityEngine;

namespace MonsterDigger.Exploration
{
    public sealed class DecorativeGhost : MonoBehaviour
    {
        [SerializeField] private Transform viewer;
        [SerializeField] private Vector3 drift = new(1.4f, .19f, .56f);
        [SerializeField] private float phase;
        [SerializeField] private float speed = .54f;
        private Vector3 origin;

        public void Configure(Transform camera, float offset)
        {
            viewer = camera;
            phase = offset;
        }

        private void Awake() => origin = transform.localPosition;

        private void Update()
        {
            if ((viewer.position - transform.position).sqrMagnitude > 36f * 36f)
                return;
            float time = Time.time * speed + phase;
            transform.localPosition = origin + Vector3.Scale(drift,
                new Vector3(Mathf.Sin(time), Mathf.Sin(time * 2.4f), Mathf.Cos(time * .94f)));
        }
    }
}
