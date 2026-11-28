using UnityEngine;

namespace Brototo.Gameplay
{
    /// <summary>Moves the stock anchor only, so a collected ingredient keeps its flight/carry pose.</summary>
    public sealed class StockMotion : MonoBehaviour
    {
        [SerializeField] private Vector3 positionAmplitude = new Vector3(0.012f, 0.018f, 0.012f);
        [SerializeField] private Vector3 rotationAmplitude = new Vector3(4f, 8f, 3f);
        [SerializeField, Min(0.1f)] private float speed = 1.8f;
        [SerializeField] private float phaseOffset;
        private Vector3 restPosition, targetPosition;
        private Quaternion restRotation;
        private float elapsed;
        private bool initialized;
        public void Configure(float phase) => phaseOffset = phase;
        public void SetRestPosition(Vector3 position, bool snap)
        {
            targetPosition = position;
            if (snap || !initialized)
            {
                restPosition = position;
                transform.localPosition = position;
            }
        }
        private void Awake()
        {
            restPosition = targetPosition = transform.localPosition;
            restRotation = transform.localRotation;
            initialized = true;
        }
        private void Update()
        {
            elapsed += Time.deltaTime * speed;
            restPosition = Vector3.MoveTowards(restPosition, targetPosition, 3f * Time.deltaTime);
            float t = elapsed + phaseOffset;
            var wave = new Vector3(Mathf.Sin(t), Mathf.Sin(t * 1.13f + 1.7f), Mathf.Sin(t * 0.83f + 3.1f));
            transform.localPosition = restPosition + Vector3.Scale(positionAmplitude, wave);
            transform.localRotation = restRotation * Quaternion.Euler(Vector3.Scale(rotationAmplitude, wave));
        }
        private void OnDisable()
        {
            if (!initialized) return;
            restPosition = targetPosition;
            transform.SetLocalPositionAndRotation(restPosition, restRotation);
            elapsed = 0f;
        }
    }
}
