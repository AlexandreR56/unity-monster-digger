using Brototo.Lighting;
using UnityEngine;

namespace MonsterDigger.Exploration
{
    public sealed class PointOfInterestLightController : MonoBehaviour
    {
        public enum GateState { Locked, Available, Open }

        [SerializeField] private GateState state;
        [SerializeField] private FakeLightSource ground;
        [SerializeField] private FakeLightSource emblem;
        [SerializeField] private Color locked = new Color(1f, .23f, .21f);
        [SerializeField] private Color available = new Color(1f, .76f, .32f);

        public void Configure(FakeLightSource threshold, FakeLightSource lockGlow)
        {
            ground = threshold;
            emblem = lockGlow;
            Apply();
        }

        public void SetState(GateState newState)
        {
            state = newState;
            Apply();
        }

        private void OnEnable() => Apply();

        private void Apply()
        {
            if (ground == null || emblem == null)
                return;
            Color tint = state == GateState.Available ? available : locked;
            float strength = state == GateState.Open ? 0f : state == GateState.Available ? .32f : .16f;
            ground.SetLight(tint, 1.55f, strength);
            emblem.SetLight(tint, .41f, strength * .85f);
        }
    }
}
