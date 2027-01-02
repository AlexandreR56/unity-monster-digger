using UnityEngine;

namespace Brototo.Gameplay
{
    /// <summary>Pure presentation of an already committed reward; never modifies the wallet.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class CoinRewardFeedback : MonoBehaviour
    {
        private enum Spread { Encounter, Chest, Daily, Scattered, LargeReward }
        private const float GroundProbeHeight = .18f;
        private const float GroundProbeDistance = .45f;
        [SerializeField] private GameObject coinPrefab;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private RectTransform wallet;
        [SerializeField] private AudioSource collectSound;
        [SerializeField, Range(6, 24)] private int coinCount = 15;
        [SerializeField, Min(.1f)] private float fallSeconds = .45f;
        [SerializeField, Min(0f)] private float groundPause = .35f;
        [SerializeField, Min(.1f)] private float flightSeconds = .65f;
        [SerializeField, Min(.04f)] private float coinStaggerSeconds = .08f;
        [SerializeField, Min(.01f)] private float counterStepSeconds = .08f;
        [SerializeField, Min(.01f)] private float walletPunchSeconds = .12f;
        [SerializeField, Range(0f, .2f)] private float walletPunchAmount = .08f;
        private struct Flight
        {
            public Vector3 start, landing;
            public Quaternion landingRotation;
            public float elapsed, liftAt, size, arc;
            public int value;
        }
        private Transform[] coins;
        private Renderer[][] coinRenderers;
        private Flight[] flights;
        private int pooledCoins;
        private readonly RaycastHit[] groundHits = new RaycastHit[8];
        private int airborneValue;
        private float arrivingValue, counterSpeed, walletPulse;
        private float nextArrivalSound;
        private Quaternion flatRotation = Quaternion.identity;
        private float restingHeight = .016f;
        private Vector3 walletScale;
        public CoinPaymentFeedback CreatePaymentFeedback(Transform parent, int capacity) =>
            coinPrefab != null ? new CoinPaymentFeedback(coinPrefab, parent, capacity) : null;

        public AudioClip CoinClip => collectSound != null ? collectSound.clip : null;
        public bool IsPlaying => airborneValue > 0 || arrivingValue > 0f || walletPulse > 0f;
        public int DisplayBalance(int committed) => Mathf.Max(0, committed - airborneValue - Mathf.CeilToInt(arrivingValue));

        public void Configure(GameObject prefab, Camera camera, RectTransform counter, AudioSource sound)
        { coinPrefab = prefab; worldCamera = camera; wallet = counter; collectSound = sound; }

        private void Awake()
        {
            coinCount = Mathf.Clamp(coinCount, 6, 24);
            coins = new Transform[coinCount]; flights = new Flight[coinCount];
            coinRenderers = new Renderer[coinCount][];
            if (wallet == null || worldCamera == null || coinPrefab == null)
            {
                Debug.LogError("[Brototo] Coin feedback requires a prefab, world camera and wallet target.", this);
                enabled = false;
                return;
            }
            walletScale = wallet.localScale;
            GrowPool(coinCount, coinCount);
        }

        private void GrowPool(int capacity, int batch)
        {
            if (capacity > coins.Length)
            {
                System.Array.Resize(ref coins, capacity);
                System.Array.Resize(ref coinRenderers, capacity);
                System.Array.Resize(ref flights, capacity);
            }
            int end = Mathf.Min(capacity, pooledCoins + batch);
            for (; pooledCoins < end; pooledCoins++)
            {
                int i = pooledCoins;
                coins[i] = Instantiate(coinPrefab, transform).transform;
                if (i < coinCount) coinRenderers[i] = CoinOutline.Configure(coins[i].gameObject);
                else
                {
                    // The large shower shares the gold mesh and avoids two outline passes per extra coin.
                    if (coins[i].TryGetComponent<Outline>(out var outline)) outline.enabled = false;
                    coinRenderers[i] = coins[i].GetComponentsInChildren<Renderer>(true);
                }
                if (i == 0 && coinRenderers[i].Length > 0) MeasureGroundPose(coins[i], coinRenderers[i][0]);
                CoinOutline.SetVisible(coinRenderers[i], false);
            }
        }

        private void MeasureGroundPose(Transform coin, Renderer surface)
        {
            Vector3 size = surface.localBounds.size;
            Vector3 faceNormal = size.z <= Mathf.Min(size.x, size.y) ? Vector3.forward
                : size.x < size.y ? Vector3.right : Vector3.up;
            Vector3 worldNormal = surface.transform.TransformDirection(faceNormal);
            flatRotation = Quaternion.FromToRotation(coin.InverseTransformDirection(worldNormal), Vector3.up);
            coin.rotation = flatRotation;
            // Keep the coin slightly above the sampled ground.
            restingHeight = Mathf.Max(0f, coin.position.y - surface.bounds.min.y) + .016f;
        }

        public bool Play(Vector3 origin, Vector3 ground, int reward) => PlayReward(origin, ground, reward, Spread.Encounter);

        public bool PlayChest(Vector3 center, int reward)
        {
            Vector3 floor = center;
            floor.y = FindGroundHeight(center - Vector3.up * .42f + Vector3.forward);
            return PlayReward(center + Vector3.up * .52f, floor, reward, Spread.Chest);
        }

        public bool PlayDailyReward(Vector3 playerFeet, int reward) => PlayGroundReward(playerFeet, reward, Spread.Daily);

        public bool PlayLargeReward(Vector3 feet, int reward)
        {
            if (!isActiveAndEnabled || worldCamera == null || coins == null || reward <= 0) return false;
            int occupied = CountOccupiedCoins(pooledCoins);
            GrowPool(Mathf.Max(pooledCoins, occupied + reward), reward);
            return PlayGroundReward(feet, reward, Spread.LargeReward);
        }

        private bool PlayGroundReward(Vector3 feet, int reward, Spread spread)
        {
            if (worldCamera == null) return false;
            Vector3 towardCamera = Vector3.ProjectOnPlane(-worldCamera.transform.forward, Vector3.up).normalized;
            Vector3 ground = feet + towardCamera * .8f;
            ground.y = FindGroundHeight(ground);
            Vector3 origin = (spread == Spread.LargeReward ? feet : ground) + Vector3.up * 1.45f;
            return PlayReward(origin, ground, reward, spread);
        }

        public void PrepareScatteredReward(int reward)
        {
            if (isActiveAndEnabled && coins != null) GrowPool(coinCount + reward, 8);
        }

        public bool PlayScatteredReward(Vector3 feet, int reward)
        {
            if (!isActiveAndEnabled || worldCamera == null || coins == null || reward <= 0) return false;
            int occupied = CountOccupiedCoins(pooledCoins);
            GrowPool(Mathf.Max(coinCount + reward, occupied + reward), int.MaxValue - pooledCoins);
            Vector3 towardCamera = Vector3.ProjectOnPlane(-worldCamera.transform.forward, Vector3.up).normalized;
            Vector3 ground = feet + towardCamera * .8f;
            ground.y = FindGroundHeight(ground);
            return PlayReward(ground + Vector3.up * 1.6f, ground, reward, Spread.Scattered);
        }

        private int CountOccupiedCoins(int limit)
        {
            int occupied = 0;
            for (int i = 0; i < limit; i++) if (flights[i].value != 0) occupied++;
            return occupied;
        }

        private float FindGroundHeight(Vector3 point)
        {
            // The controller's feet can sit below the visible ground within its skin width.
            // Sample only nearby surfaces so the pile cannot land on top of tall props.
            int count = Physics.RaycastNonAlloc(point + Vector3.up * GroundProbeHeight, Vector3.down, groundHits,
                GroundProbeDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float highest = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = groundHits[i];
                if (hit.normal.y < .65f || hit.collider is CharacterController || hit.collider.attachedRigidbody != null) continue;
                highest = Mathf.Max(highest, hit.point.y);
            }
            return float.IsNegativeInfinity(highest) ? point.y : highest;
        }

        private bool PlayReward(Vector3 origin, Vector3 ground, int reward, Spread spread)
        {
            if (!isActiveAndEnabled || flights == null || reward <= 0) return false;
            bool fullPile = spread == Spread.Scattered || spread == Spread.LargeReward;
            int count = fullPile ? reward : Mathf.Min(reward, spread is Spread.Daily or Spread.Chest ? coinCount : coinCount / 3);
            int limit = fullPile ? pooledCoins : coinCount;
            count = Mathf.Min(count, limit - CountOccupiedCoins(limit));
            if (count == 0) return false;
            // Let the larger daily pile sit together briefly before the first coin lifts off.
            float stagger = spread == Spread.Scattered ? .006f : spread != Spread.Encounter && count > 1
                ? Mathf.Min(coinStaggerSeconds, groundPause * .6f / (count - 1)) : coinStaggerSeconds;
            airborneValue += reward;
            int launched = 0;
            for (int i = 0; i < limit; i++)
            {
                if (flights[i].value > 0) continue;
                float angle = launched * 2.4f;
                float radius = spread == Spread.Scattered ? 1.35f * Mathf.Sqrt((launched + .5f) / count) : .24f + launched * .085f;
                if (spread == Spread.Chest) radius = 1.02f + .7f * Mathf.Repeat(launched * .37f, 1f);
                Vector3 scatter = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                Vector3 landing = ground + scatter;
                if (spread != Spread.Encounter) landing.y = FindGroundHeight(landing);
                landing.y += restingHeight;
                Vector3 start = origin;
                start.y = Mathf.Max(start.y, landing.y + .3f);
                flights[i] = new Flight { start = start, landing = landing,
                    landingRotation = Quaternion.AngleAxis(i * 37f, Vector3.up) * flatRotation,
                    elapsed = -launched * stagger,
                    arc = spread == Spread.Chest ? .92f + .15f * (launched % 4) : .5f,
                    liftAt = fallSeconds + groundPause + (spread == Spread.Scattered ? (count - 1 - launched) * stagger + launched * .008f : 0f),
                    size = spread == Spread.Scattered ? .72f : 1f,
                    value = reward / count + (launched < reward % count ? 1 : 0) };
                if (++launched == count) break;
            }
            return true;
        }

        private void LateUpdate()
        {
            if (!IsPlaying || Time.deltaTime <= 0f) return;
            int arrived = 0;
            Vector2 destination = RectTransformUtility.WorldToScreenPoint(null, wallet.position);
            for (int i = 0; i < pooledCoins; i++)
            {
                ref var flight = ref flights[i];
                if (flight.value == 0) continue;
                flight.elapsed += Time.deltaTime;
                float time = flight.elapsed;
                float flyStart = flight.liftAt;
                bool active = time >= 0f && time < flyStart + flightSeconds;
                CoinOutline.SetVisible(coinRenderers[i], active);
                if (time >= flyStart + flightSeconds)
                {
                    arrived += flight.value;
                    airborneValue -= flight.value;
                    flight = default;
                    continue;
                }
                if (!active) continue;
                Transform coin = coins[i];
                Quaternion spin = Quaternion.Euler(70f, time * 540f + i * 30f, 20f);
                coin.localScale = Vector3.one * flight.size;
                if (time < fallSeconds)
                {
                    float t = time / fallSeconds;
                    coin.position = Vector3.Lerp(flight.start, flight.landing, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * flight.arc);
                    coin.rotation = Quaternion.Slerp(spin, flight.landingRotation, Mathf.SmoothStep(0f, 1f, (t - .68f) / .32f));
                }
                else if (time < flyStart)
                {
                    float bounce = Mathf.Clamp01((time - fallSeconds) / .14f);
                    coin.SetPositionAndRotation(flight.landing + Vector3.up * (Mathf.Sin(bounce * Mathf.PI) * .045f),
                        flight.landingRotation);
                }
                else
                {
                    float t = Mathf.SmoothStep(0f, 1f, (time - flyStart) / flightSeconds);
                    Vector3 screenStart = worldCamera.WorldToScreenPoint(flight.landing);
                    Vector2 screen = Vector2.Lerp(new Vector2(screenStart.x, screenStart.y), destination, t)
                        + Vector2.up * (Mathf.Sin(t * Mathf.PI) * worldCamera.pixelHeight * .044f);
                    float near = worldCamera.nearClipPlane;
                    float startDepth = Mathf.Max(near + .05f, screenStart.z);
                    float depth = Mathf.Lerp(startDepth, Mathf.Min(startDepth, near + 1.5f), Mathf.Sqrt(t));
                    // Compensate for perspective as the coin approaches the camera.
                    float perspective = worldCamera.orthographic ? 1f : depth / startDepth;
                    coin.localScale = Vector3.one * (flight.size * Mathf.Lerp(1f, .55f, t) * perspective);
                    Vector3 position = worldCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
                    coin.SetPositionAndRotation(position, Quaternion.Slerp(flight.landingRotation, spin, Mathf.Clamp01(t * 4f)));
                }
            }
            walletPulse = Mathf.Max(0f, walletPulse - Time.deltaTime / Mathf.Max(.01f, walletPunchSeconds));
            if (arrived > 0)
            {
                arrivingValue += arrived;
                counterSpeed = arrivingValue / Mathf.Max(.01f, counterStepSeconds);
                walletPulse = 1f;
                // A shower can bring several arrivals every frame. Keep the chimes distinct.
                if (Time.time >= nextArrivalSound && collectSound != null && collectSound.clip != null)
                {
                    collectSound.PlayOneShot(collectSound.clip);
                    nextArrivalSound = Time.time + .045f;
                }
            }
            arrivingValue = Mathf.MoveTowards(arrivingValue, 0f, counterSpeed * Time.deltaTime);
            wallet.localScale = walletScale * (1f + walletPunchAmount * walletPulse);
        }

        public void Clear(bool stopSound = true)
        {
            airborneValue = 0;
            arrivingValue = walletPulse = 0f;
            nextArrivalSound = 0f;
            if (flights != null) System.Array.Clear(flights, 0, flights.Length);
            if (stopSound && collectSound != null) collectSound.Stop();
            if (coinRenderers != null) foreach (var renderers in coinRenderers) if (renderers != null) CoinOutline.SetVisible(renderers, false);
            if (wallet != null && walletScale != Vector3.zero) wallet.localScale = walletScale;
        }
        private void OnDisable() => Clear();
        private void OnApplicationPause(bool paused) { if (paused) Clear(); }
        private void OnApplicationFocus(bool focused) { if (!focused) Clear(); }
    }
}
