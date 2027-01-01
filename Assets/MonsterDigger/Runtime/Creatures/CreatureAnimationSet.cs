using UnityEngine;

namespace MonsterDigger.Creatures
{
    internal enum CreatureGait { Light, Undead, Heavy, Mutant, Predator }

    internal readonly struct CreatureMotion
    {
        internal readonly AnimationClip Run, Idle, Arrival, Crawl;
        internal readonly float Pace, Lean;
        internal readonly CreatureGait Gait;

        internal CreatureMotion(CreatureGait gait, float pace, float lean, AnimationClip run = null,
            AnimationClip idle = null, AnimationClip arrival = null, AnimationClip crawl = null)
        {
            Gait = gait;
            Pace = pace;
            Lean = lean;
            Run = run;
            Idle = idle;
            Arrival = arrival;
            Crawl = crawl;
        }
    }

    public sealed class CreatureAnimationSet : ScriptableObject
    {
        [SerializeField] private AnimationClip lightRun, zombieRun, mutantRun, runningCrawl;
        [SerializeField] private AnimationClip zombieIdle, zombieCrawl, zombieScream, mutantRoar;

        internal CreatureMotion Select(MonsterRigBinder creature)
        {
            string torso = creature.PartAt(AnatomicalSlot.Torso)?.Family;
            string head = creature.PartAt(AnatomicalSlot.Head)?.Family;
            string leftLeg = creature.PartAt(AnatomicalSlot.LeftLeg)?.Family;
            string rightLeg = creature.PartAt(AnatomicalSlot.RightLeg)?.Family;
            bool twoArms = creature.PartAt(AnatomicalSlot.LeftArm) != null &&
                creature.PartAt(AnatomicalSlot.RightArm) != null;
            bool twoLegs = leftLeg != null && rightLeg != null;

            // Matching legs drive the gait. The torso leads the stance and the head chooses its expression.
            string legs = leftLeg != null && leftLeg == rightLeg ? leftLeg : torso;
            AnimationClip arrival = twoArms && twoLegs ? head switch
            {
                "Frankenstein" or "Mummy" => zombieScream,
                "Demon" or "Werewolf" => mutantRoar,
                _ => null
            } : null;
            AnimationClip idle = twoLegs && (torso is "Frankenstein" or "Mummy") ? zombieIdle : null;
            AnimationClip crawl = leftLeg == null && rightLeg == null && twoArms ? zombieCrawl : null;
            return legs switch
            {
                "Golem" or "InfernalGuard" or "Azrak" => new(CreatureGait.Heavy, .83f, 4f, mutantRun, idle, arrival, crawl),
                "Frankenstein" => new(CreatureGait.Undead, .91f, 7f, zombieRun, idle, arrival, crawl),
                "Mummy" => new(CreatureGait.Undead, 1.03f, 9f, zombieRun, idle, arrival, crawl),
                "Demon" or "Ashborn" => new(CreatureGait.Mutant, 1.07f, 6f, mutantRun, idle, arrival, crawl),
                "Werewolf" => new(CreatureGait.Predator, 1.12f, 9f, twoArms ? runningCrawl : lightRun, idle, arrival, crawl),
                _ => new(CreatureGait.Light, 1.16f, 1f, lightRun, idle, arrival, crawl)
            };
        }
    }
}
