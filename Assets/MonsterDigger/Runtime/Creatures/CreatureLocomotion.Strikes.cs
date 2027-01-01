using UnityEngine;

namespace MonsterDigger.Creatures
{
    internal sealed partial class CreatureLocomotion
    {
        private enum Stroke
        {
            Body, Jab, Hammer, Smash, Claw, Grasp, Hook, Uppercut, Blade, Dagger, Shield, Shot
        }

        private Stroke leftStyle, rightStyle;
        private bool alternate, braced;
        private Quaternion leftFootRest, rightFootRest;
        internal bool StrikesLeft { get; private set; }
        internal bool BladeSweep { get; private set; }
        internal bool ClawSweep { get; private set; }

        private static Stroke ArmStyle(BodyPartDefinition arm)
        {
            if (arm == null) return Stroke.Body;
            if (arm.ShotRange > 0) return Stroke.Shot;
            if (arm.ShieldReduction > 0) return Stroke.Shield;
            return arm.Family switch
            {
                "VioletSkeletonWarrior" => Stroke.Blade,
                "SkeletonPirate" => Stroke.Dagger,
                "Werewolf" => Stroke.Claw,
                "Frankenstein" => Stroke.Hammer,
                "Golem" or "InfernalGuard" => Stroke.Smash,
                "Mummy" => Stroke.Grasp,
                "Demon" or "Azrak" => Stroke.Hook,
                "Ashborn" => Stroke.Uppercut,
                _ => Stroke.Jab
            };
        }

        private void RollSpecial() => Special = Random.Range(0, 6) == 0;

        internal void CompleteStrike(bool shot)
        {
            EndStrike();
            if (!shot) alternate = !alternate;
            RollSpecial();
        }

        internal void EndStrike()
        {
            hips.localPosition = hipsRest;
            if (!braced) return;
            ResetStance();
            braced = false;
        }

        private void ResetStance()
        {
            leftLeg.Pose(0);
            rightLeg.Pose(0);
            leftShin.Pose(0);
            rightShin.Pose(0);
            if (leftFoot != null) leftFoot.localRotation = leftFootRest;
            if (rightFoot != null) rightFoot.localRotation = rightFootRest;
        }

        // Solve in world space so the stance works for both companions and scaled bosses.
        private void Brace(Joint thigh, Joint shin, Transform foot, Vector3 correction)
        {
            if (correction.sqrMagnitude < .000001f) return;
            Vector3 hip = thigh.Bone.position;
            Vector3 knee = shin.Bone.position;
            Vector3 ankle = foot.position;
            Vector3 target = ankle + correction;
            float upper = Vector3.Distance(hip, knee);
            float lower = Vector3.Distance(knee, ankle);
            float span = Mathf.Clamp(Vector3.Distance(hip, target), Mathf.Abs(upper - lower) + .001f, upper + lower);
            Vector3 axis = (target - hip).normalized;
            Vector3 bend = Vector3.ProjectOnPlane(creature.forward, axis).normalized;
            float along = (span * span + upper * upper - lower * lower) / (2f * span);
            float height = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            Vector3 desired = axis * along + bend * height;
            Quaternion sole = foot.rotation;
            thigh.Bone.rotation = Quaternion.FromToRotation(knee - hip, desired) * thigh.Bone.rotation;
            shin.Bone.rotation = Quaternion.FromToRotation(foot.position - shin.Bone.position,
                axis * span - desired) * shin.Bone.rotation;
            foot.rotation = sole;
        }

        private bool LeadLeft(bool shot)
        {
            if (shot && ShotRange > 0) return shootsLeft;
            if (leftHand == null) return false;
            if (rightHand == null) return true;
            if (leftStyle == Stroke.Shield) return false;
            if (rightStyle == Stroke.Shield) return true;
            return alternate;
        }

        internal Vector3 ShotOrigin
        {
            get
            {
                Transform hand = LeadLeft(true) ? leftHand : rightHand;
                return hand != null ? hand.position : creature.position + Vector3.up;
            }
        }

        internal float LaunchAt => ShotRange > 0f ? .075f : .125f;

        // Elapsed excludes the encounter's extra warning. Poses share the simulation clock.
        internal void Attack(Vector3 target, float elapsed, float dt, bool shot, float warning = 0f)
        {
            DestroyWalk();
            Vector3 direction = CreatureArmy.Horizontal(target - creature.position);
            if (direction.sqrMagnitude > .001f)
                creature.rotation = Quaternion.RotateTowards(creature.rotation, Facing(direction), 720f * dt);

            StrikesLeft = LeadLeft(shot);
            Stroke style = shot ? Stroke.Shot : StrikesLeft ? leftStyle : rightStyle;
            bool slam = !shot && Family == "Frankenstein" && Special;
            bool heavy = slam || (style is Stroke.Smash or Stroke.Hammer);
            bool sweep = style is Stroke.Claw or Stroke.Hook or Stroke.Blade;
            bool both = slam || (style == Stroke.Smash && leftStyle == rightStyle && alternate);
            BladeSweep = !slam && (style is Stroke.Blade or Stroke.Dagger);
            ClawSweep = !slam && style == Stroke.Claw;
            float side = StrikesLeft ? -1f : 1f;
            float contact = shot ? LaunchAt : ArmyCombat.ImpactAt;
            float drive = shot ? .055f : heavy ? .14f : sweep ? .115f : .085f;
            float load = Ease((elapsed + warning) / (contact - drive + warning));
            float release = Ease((elapsed - contact + drive) / drive);
            float windup = load * (1f - release);
            float recover = contact + (heavy ? .08f : .05f);
            float strike = release * (1f - Ease((elapsed - recover) / (ArmyCombat.StrikeDuration - recover)));
            float recoil = shot && ShotRange > 0 ? Ease((elapsed - contact) / .05f) * (1f - Ease((elapsed - contact - .05f) / .13f)) : 0f;

            float jump = slam ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(elapsed / contact)) * (.34f + .46f * Dominance) : 0f;
            float extension = Mathf.Min(.23f, direction.magnitude * .17f);
            float lean = shot ? -.075f * recoil : extension * strike - (heavy ? .11f : .065f) * windup;
            float dip = (heavy ? .085f : .04f) * windup + (heavy ? .055f : 0f) * strike;
            Vector3 forward = direction.normalized;
            // Lower the hips enough for the trailing foot to reach its original support point.
            if (CanWalk) dip += lean * lean * .75f;
            Vector3 offset = forward * lean + Vector3.up * (jump - dip);
            hips.localPosition = hipsRest + hips.parent.InverseTransformVector(offset);

            if (CanWalk)
            {
                ResetStance();
                braced = true;
                Vector3 support = Vector3.up * jump - offset;
                Vector3 step = shot || both ? Vector3.zero :
                    forward * (extension * .8f * strike) + Vector3.up * (.16f * strike * (1f - strike));
                Brace(leftLeg, leftShin, leftFoot, StrikesLeft ? support + step : support);
                Brace(rightLeg, rightShin, rightFoot, StrikesLeft ? support : support + step);
            }

            float twist = both || shot ? 0f : side * (sweep ? 29f : 15f) * (windup - strike);
            float pitch = shot ? -9f * recoil : heavy ? -24f * windup + 34f * strike :
                style == Stroke.Uppercut ? 20f * windup - 8f * strike :
                style == Stroke.Body ? -24f * windup + 42f * strike : -13f * windup + 21f * strike;
            spine.Pose(pitch, twist);
            head.Pose(style == Stroke.Body ? 16f * strike : -pitch * .38f, -twist * .55f);
            PoseStrikeArm(StrikesLeft, slam ? Stroke.Hammer : style, windup, strike, recoil);
            if (both && (StrikesLeft ? rightStyle : leftStyle) != Stroke.Shield)
                PoseStrikeArm(!StrikesLeft, Stroke.Hammer, windup, strike, 0f);
            else
                GuardArm(!StrikesLeft, -.14f * strike);
            Flinch();
        }

        private void PoseGuard(float lift)
        {
            GuardArm(true, lift);
            GuardArm(false, lift);
        }

        private void GuardArm(bool left, float lift)
        {
            float side = left ? -1f : 1f;
            if ((left ? leftStyle : rightStyle) == Stroke.Shield)
                AimArm(left, new Vector3(side * .24f, -.62f, .72f), new Vector3(-side * .39f, .48f, .78f));
            else
                AimArm(left, new Vector3(side * .34f, -.91f, .26f + lift), new Vector3(-side * .16f, -.33f + lift, .87f));
        }

        // Directions in character space keep mirrored ARP joints and attached props aligned.
        private void PoseStrikeArm(bool left, Stroke style, float load, float hit, float recoil)
        {
            if (style == Stroke.Body) return;
            Vector3 upper = style == Stroke.Shield ? new(.24f, -.62f, .72f) : new(.34f, -.91f, .26f);
            Vector3 lower = style == Stroke.Shield ? new(-.39f, .48f, .78f) : new(-.16f, -.33f, .87f);
            void Pose(Vector3 windArm, Vector3 windForearm, Vector3 arm, Vector3 forearm)
            {
                upper += (windArm - upper) * load + (arm - upper) * hit;
                lower += (windForearm - lower) * load + (forearm - lower) * hit;
            }

            switch (style)
            {
                case Stroke.Shot:
                    if (ShotRange > 0)
                    {
                        Pose(new(.42f,-.5f,.5f), new(.1f,.42f,.8f), new(.16f,-.18f,.95f), new(0,.04f,1));
                        lower.y += .35f * recoil;
                    }
                    else
                        Pose(new(.67f,.42f,-.5f), new(-.1f,.86f,-.48f), new(.24f,.2f,.94f), new(-.2f,.3f,.93f));
                    break;
                case Stroke.Hammer:
                case Stroke.Smash:
                    Pose(new(.56f,.76f,.18f), new(.04f,.86f,-.4f), new(.27f,-.42f,.85f), new(-.2f,-.52f,.83f));
                    break;
                case Stroke.Claw:
                case Stroke.Blade:
                    Pose(new(.95f,.27f,-.16f), new(.33f,.48f,.78f), new(-.1f,-.22f,.95f), new(-.62f,-.34f,.76f));
                    break;
                case Stroke.Hook:
                    Pose(new(.98f,-.14f,-.15f), new(.2f,.21f,.9f), new(.42f,-.1f,.88f), new(-.88f,.1f,.47f));
                    break;
                case Stroke.Uppercut:
                    Pose(new(.41f,-.83f,-.39f), new(.18f,-.59f,.78f), new(.1f,-.12f,.99f), new(-.26f,.8f,.55f));
                    break;
                case Stroke.Grasp:
                    Pose(new(.54f,-.55f,.62f), new(.2f,.72f,.67f), new(.1f,.13f,.98f), new(-.27f,-.16f,.95f));
                    break;
                case Stroke.Shield:
                    Pose(new(.34f,-.8f,.14f), new(-.45f,.68f,.57f), new(.2f,-.2f,.95f), new(-.45f,.42f,.78f));
                    break;
                case Stroke.Dagger:
                    Pose(new(.32f,-.73f,-.58f), new(.08f,.1f,.98f), new(.11f,-.33f,.94f), new(-.13f,.26f,.96f));
                    break;
                default:
                    Pose(new(.46f,-.78f,-.42f), new(-.12f,.62f,.76f), new(.18f,-.17f,.96f), new(-.25f,.05f,.97f));
                    break;
            }
            if (left) { upper.x = -upper.x; lower.x = -lower.x; }
            AimArm(left, upper, lower);
        }
    }
}
