using UnityEngine;

namespace Brototo.Gameplay
{
    /// <summary>Reusable coin visuals shared by station payments.</summary>
    public sealed class CoinPaymentFeedback
    {
        private struct Flight
        {
            public Transform visual, destination;
            public Renderer[] renderers;
            public Vector3 start, destinationOffset, restingScale;
            public float elapsed, duration, height;
            public bool active, finisher;
        }

        private readonly Flight[] flights;
        public int ActiveCount { get; private set; }
        public bool HasCapacity => ActiveCount < flights.Length;

        public CoinPaymentFeedback(GameObject prefab, Transform parent, int capacity)
        {
            flights = new Flight[capacity];
            for (int i = 0; i < flights.Length; i++)
            {
                var visual = Object.Instantiate(prefab, parent).transform;
                visual.name = "Purchase Coin " + (i + 1);
                flights[i].renderers = CoinOutline.Configure(visual.gameObject);
                CoinOutline.SetVisible(flights[i].renderers, false);
                flights[i].visual = visual;
                flights[i].restingScale = visual.localScale;
            }
        }

        public void Launch(Vector3 start, Transform destination, Vector3 offset, float duration, float height, bool finisher)
        {
            for (int i = 0; i < flights.Length; i++)
            {
                if (flights[i].active) continue;
                ref var flight = ref flights[i];
                flight.start = start; flight.destination = destination; flight.destinationOffset = offset;
                flight.duration = Mathf.Max(.01f, duration); flight.height = height;
                flight.elapsed = 0f; flight.active = true; flight.finisher = finisher;
                flight.visual.SetPositionAndRotation(start, Quaternion.Euler(70f, 0f, 20f));
                flight.visual.localScale = flight.restingScale;
                CoinOutline.SetVisible(flight.renderers, true);
                ActiveCount++;
                return;
            }
        }

        public int Tick(float deltaTime)
        {
            int arrivals = 0;
            for (int i = 0; i < flights.Length; i++)
            {
                ref var flight = ref flights[i];
                if (!flight.active) continue;
                flight.elapsed += deltaTime;
                float t = Mathf.Clamp01(flight.elapsed / flight.duration);
                if (flight.destination == null || t >= 1f)
                {
                    if (flight.destination != null)
                        flight.visual.SetPositionAndRotation(flight.destination.position + flight.destinationOffset,
                            Quaternion.Euler(70f, 0f, 20f));
                    flight.active = false; flight.destination = null;
                    CoinOutline.SetVisible(flight.renderers, false);
                    ActiveCount--; arrivals++;
                    continue;
                }
                Vector3 end = flight.destination.position + flight.destinationOffset;
                float travel = flight.finisher ? Mathf.SmoothStep(0f, 1f, t) : t;
                flight.visual.position = Vector3.Lerp(flight.start, end, travel)
                    + Vector3.up * (4f * flight.height * travel * (1f - travel));
                // Complete the flip while airborne, then approach the destination in a stable pose.
                float flip = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / .8f));
                flight.visual.rotation = flight.finisher
                    ? Quaternion.Euler(70f, 0f, 20f) * Quaternion.Euler(360f * flip, 0f, 0f)
                    : Quaternion.Euler(70f, flight.elapsed * 540f, 20f);
            }
            return arrivals;
        }

        public void Clear()
        {
            for (int i = 0; i < flights.Length; i++)
            {
                flights[i].active = false; flights[i].destination = null;
                if (flights[i].visual != null)
                {
                    flights[i].visual.localScale = flights[i].restingScale;
                    CoinOutline.SetVisible(flights[i].renderers, false);
                }
            }
            ActiveCount = 0;
        }

        public void Dispose()
        {
            foreach (var flight in flights)
                if (flight.visual != null) Object.Destroy(flight.visual.gameObject);
        }
    }
}
