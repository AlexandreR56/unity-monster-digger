using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MonsterDigger.Exploration
{
    [DisallowMultipleComponent]
    public sealed class SwampWater : MonoBehaviour
    {
        public static readonly Vector3 Arrival = new(0f, .02f, 83.2f);
        public const float SurfaceHeight = .13f;

        [Serializable]
        public struct Pool
        {
            public Vector2 center, radii;
            public float orientation, phase;

            public float Outline(float radians) =>
                1f + .11f * Mathf.Sin(radians * 3f + phase) + .075f * Mathf.Cos(radians * 5f - phase);

            public Vector2 Point(float angle, float radius)
            {
                float extent = radius * Outline(angle);
                return center + Rotate(new Vector2(radii.x * Mathf.Cos(angle), radii.y * Mathf.Sin(angle))
                    * extent, orientation * Mathf.Deg2Rad);
            }

            public bool Covers(Vector2 point)
            {
                Vector2 delta = point - center;
                float reach = Mathf.Max(radii.x, radii.y) * 1.19f;
                if (delta.sqrMagnitude > reach * reach) return false;
                Vector2 local = Rotate(delta, -orientation * Mathf.Deg2Rad);
                local = new Vector2(local.x / radii.x, local.y / radii.y);
                return local.sqrMagnitude <= Mathf.Pow(Outline(Mathf.Atan2(local.y, local.x)), 2f);
            }

            private static Vector2 Rotate(Vector2 point, float angle)
            {
                float sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
                return new Vector2(point.x * cos - point.y * sin, point.x * sin + point.y * cos);
            }
        }

        [SerializeField] private Pool[] pools;
        [SerializeField] private Transform tallScenery;
        [SerializeField] private ParticleSystem ripples, splashes;
        [SerializeField, Range(.1f, 1f)] private float splashHeight = 1f;
        public void SetSplashHeight(float height) => splashHeight = Mathf.Clamp(height, .1f, 1f);
        private readonly Dictionary<Transform, Vector3> footsteps = new();
        private const int EffectLimit = 12;
        private readonly ParticleSystem[] ripplePool = new ParticleSystem[EffectLimit];
        private readonly ParticleSystem[] splashPool = new ParticleSystem[EffectLimit];
        internal GravediggerExploration Sand { get; set; }
        private int companionSteps, nextRipple, nextSplash;
        private float nextSample;

        public void Configure(Pool[] waterPools, Transform scenery, ParticleSystem ripple, ParticleSystem splash)
        {
            pools = waterPools;
            tallScenery = scenery;
            ripples = ripple;
            splashes = splash;
        }

        internal bool CanFade(Transform mesh) => tallScenery != null && mesh.IsChildOf(tallScenery);

        internal bool Contains(Vector3 point)
        {
            Vector2 xz = new(point.x, point.z);
            foreach (Pool pool in pools)
                if (pool.Covers(xz))
                    return true;
            return false;
        }

        internal bool SampleParty()
        {
            if (Time.time < nextSample) return false;
            nextSample = Time.time + .085f;
            return true;
        }

        internal void Step(Transform actor, bool player)
        {
            Vector3 position = actor.position;
            if (!Contains(position))
            {
                if (Sand == null)
                {
                    footsteps.Remove(actor);
                    return;
                }
                if (!footsteps.TryGetValue(actor, out Vector3 last))
                {
                    footsteps[actor] = position;
                    return;
                }
                float moved = (position - last).sqrMagnitude;
                if (moved < (player ? .24f : .65f)) return;
                footsteps[actor] = position;
                if (moved < 4f && Sand.PlayerPosition.z >= 129f && position.z < 181.5f)
                    Sand.SandStep(position, player);
                return;
            }

            bool wasWet = footsteps.TryGetValue(actor, out Vector3 previous);
            float distance = wasWet ? (position - previous).sqrMagnitude : 0f;
            float stride = player ? .39f : .63f;
            if (wasWet && distance < stride * stride)
                return;
            footsteps[actor] = position;
            position.y = SurfaceHeight + .014f;
            Play(ripples, ripplePool, ref nextRipple, position, player ? .62f : .44f);
            // Alternate smaller wakes across the party so a large army cannot mask the player.
            if (player || !wasWet || (++companionSteps & 3) == 0)
                Play(splashes, splashPool, ref nextSplash, position, player ? .38f : .25f);
        }

        internal void ForgetParty() => footsteps.Clear();

        private void Play(ParticleSystem prefab, ParticleSystem[] effects, ref int cursor, Vector3 position, float scale)
        {
            for (int i = 0; i < effects.Length; i++)
            {
                int slot = (cursor + i) % effects.Length;
                ParticleSystem effect = effects[slot];
                if (effect != null && effect.IsAlive(true)) continue;
                if (effect == null)
                {
                    effect = effects[slot] = Object.Instantiate(prefab, position, prefab.transform.rotation, transform);
                    foreach (var behaviour in effect.GetComponentsInChildren<CartoonFX.CFXR_Effect>(true))
                    {
                        behaviour.clearBehavior = CartoonFX.CFXR_Effect.ClearBehavior.None;
                        behaviour.animatedLights = Array.Empty<CartoonFX.CFXR_Effect.AnimatedLight>();
                    }
                    foreach (var system in effect.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        var main = system.main;
                        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                        main.stopAction = ParticleSystemStopAction.None;
                    }
                }
                effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                effect.transform.position = position;
                var size = prefab.transform.localScale * scale;
                if (prefab == splashes) size.y *= splashHeight;
                effect.transform.localScale = size;
                effect.Play(true);
                cursor = (slot + 1) % effects.Length;
                return;
            }
        }
    }
}
