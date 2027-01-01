using UnityEngine;

namespace MonsterDigger.Creatures
{
    // Bounded pool shared by the party and enemies. The simulation owns hit timing.
    internal sealed class StrikeEffects
    {
        private sealed class Trail
        {
            internal LineRenderer Line;
            internal SpriteRenderer Bone;
            internal Vector3 Start, End;
            internal float Age, Duration, Width;
            internal bool Projectile;
        }

        private readonly Trail[] pool = new Trail[36];
        private int cursor;
        private readonly ArmySector sector;
        internal StrikeEffects(ArmySector owner) => sector = owner;

        private Trail Rent(Color color, float width, float duration, int points)
        {
            int index = cursor++ % pool.Length;
            var trail = pool[index];
            if (trail == null)
            {
                var line = new GameObject("Strike trail").AddComponent<LineRenderer>();
                line.transform.SetParent(sector.transform, false);
                line.sharedMaterial = sector.strikeMaterial;
                line.useWorldSpace = true;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.numCapVertices = 2;
                trail = pool[index] = new Trail { Line = line };
            }
            trail.Line.enabled = true;
            trail.Line.startColor = color;
            trail.Line.endColor = Color.Lerp(color, Color.white, .65f);
            trail.Line.positionCount = points;
            trail.Line.widthMultiplier = trail.Width = width;
            trail.Duration = duration;
            trail.Age = 0;
            trail.Projectile = false;
            if (trail.Bone != null) trail.Bone.enabled = false;
            return trail;
        }

        internal void Fire(CreatureLocomotion actor, Vector3 target, float flight)
        {
            if (sector.strikeMaterial == null) return;
            bool bone = actor.ShotRange <= 0f;
            var trail = Rent(bone ? Color.white : new Color(1f, .62f, .14f), .055f, flight, 2);
            trail.Start = actor.ShotOrigin;
            trail.End = target + Vector3.up * .74f;
            trail.Projectile = true;
            trail.Line.SetPosition(0, trail.Start);
            trail.Line.SetPosition(1, trail.Start);
            if (!bone || sector.boneSprite == null) return;
            if (trail.Bone == null)
            {
                trail.Bone = new GameObject("Flying bone").AddComponent<SpriteRenderer>();
                trail.Bone.transform.SetParent(trail.Line.transform, false);
                trail.Bone.sprite = sector.boneSprite;
            }
            trail.Bone.transform.position = trail.Start;
            trail.Bone.transform.localScale = Vector3.one * ((.36f + .24f * actor.Dominance) / sector.boneSprite.bounds.size.x);
            trail.Bone.enabled = true;
        }

        internal void Impact(CreatureLocomotion actor, Vector3 point)
        {
            if (sector.strikeMaterial == null) return;
            float strength = actor.Dominance;
            bool claw = actor.ClawSweep || actor.Family == "Werewolf";
            bool wrap = actor.Family == "Mummy" && actor.Special;
            if (claw || actor.BladeSweep)
            {
                Slash(actor, point, claw, strength);
                if (!actor.Special || actor.Family == "Werewolf") return;
            }
            if (!actor.Special) return;
            Color color = actor.Family switch
            {
                "Mummy" => new Color(1f,.79f,.39f),
                "Frankenstein" => new Color(.22f,1f,.79f),
                "Demon" => new Color(1f,.25f,.04f),
                "Golem" => new Color(1f,.67f,.21f),
                _ => new Color(.75f,.41f,1f)
            };
            int count = wrap ? 1 : 2;
            for (int j = 0; j < count; j++)
            {
                int points = wrap ? 64 : 25;
                var line = Rent(color, (.034f + .044f * strength) * (wrap ? 1.65f : 1f),
                    wrap ? actor.ControlDuration : .32f, points).Line;
                for (int i = 0; i < points; i++)
                {
                    float t = (float)i / (points - 1);
                    float angle = t * Mathf.PI * (wrap ? 7f : 2f);
                    float radius = wrap ? .42f : (.55f + j * .4f) * (.8f + strength * .55f);
                    Vector3 offset = new Vector3(Mathf.Cos(angle) * radius, wrap ? .15f + 1.2f * t : .19f + .07f * Mathf.Sin(7 * angle), Mathf.Sin(angle) * radius);
                    line.SetPosition(i, point + offset);
                }
            }
        }

        private void Slash(CreatureLocomotion actor, Vector3 point, bool claw, float strength)
        {
            Vector3 forward = CreatureArmy.Horizontal(point - actor.creature.position).normalized;
            if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
            Vector3 across = Vector3.Cross(Vector3.up, forward) * (actor.StrikesLeft ? -1f : 1f);
            Color tint = claw ? new Color(1f, .32f, .14f) : new Color(1f, .87f, .5f);
            int count = claw ? 2 + Mathf.RoundToInt(strength) : 1;
            for (int j = 0; j < count; j++)
            {
                var line = Rent(tint, claw ? .045f : .07f, .18f, 9).Line;
                Vector3 center = point + Vector3.up * (.83f + .13f * (j - (count - 1) * .5f));
                for (int i = 0; i < 9; i++)
                {
                    float t = i / 8f;
                    line.SetPosition(i, center + (across + Vector3.up * .74f) * ((.5f - t) * 1.15f)
                        - forward * (.21f + .26f * Mathf.Sin(t * Mathf.PI)));
                }
            }
        }

        internal void Tick(float dt)
        {
            foreach (var t in pool)
            {
                if (t == null || !t.Line.enabled) continue;
                t.Age += dt;
                float u = Mathf.Clamp01(t.Age / t.Duration);
                t.Line.widthMultiplier = t.Width * (1f - u * u * u);
                if (t.Projectile)
                {
                    bool bone = t.Bone != null && t.Bone.enabled;
                    var p = Vector3.Lerp(t.Start, t.End, u) + Vector3.up * (bone ? .64f * Mathf.Sin(u * Mathf.PI) : 0f);
                    t.Line.SetPosition(0, Vector3.Lerp(t.Start, p, .67f));
                    t.Line.SetPosition(1, p);
                    if (bone) t.Bone.transform.SetPositionAndRotation(p, Quaternion.Euler(52, 0, u * 480f));
                }
                if (u < 1f) continue;
                t.Line.enabled = false;
                if (t.Bone != null) t.Bone.enabled = false;
            }
        }

        internal void Dispose()
        {
            foreach (var t in pool)
                if (t != null && t.Line != null) Object.Destroy(t.Line.gameObject);
        }
    }
}
