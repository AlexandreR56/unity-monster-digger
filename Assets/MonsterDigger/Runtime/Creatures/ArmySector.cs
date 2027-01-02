using System;
using MonsterDigger.Exploration;
using Brototo.Gameplay;
using UnityEngine;

namespace MonsterDigger.Creatures
{
    [DisallowMultipleComponent]
    public sealed class ArmySector : MonoBehaviour
    {
        public enum Arrival { Standing, Dormant, Buried, Resting, Patrol }

        [Serializable]
        public sealed class Encounter
        {
            public string id;
            public Vector3 position;
            public BodyPartDefinition[] parts;
            [Min(1)] public int health = 22;
            [Min(1)] public int damage = 4;
            [Min(.1f)] public float speed = 1.9f;
            [Min(.5f)] public float awareness = 5f;
            [Min(1f)] public float leash = 9f;
            [Min(.2f)] public float attackInterval = 1.3f;
            [Min(.3f)] public float scale = 1f;
            public BodyPartDefinition rewardOverride;
            public AnatomicalSlot reward = AnatomicalSlot.Torso;
            public bool boss;
            public Arrival arrival;
            [Range(0f, 360f)] public float arrivalHeading = 170f;
            [Min(0f)] public float arrivalDuration;
            public bool slowEmergence;
            public Vector2 patrolOffset;
            [Min(0)] public int victoryGold;
            [Min(0)] public float attackWindup;
            public Rect arena;

            internal Encounter Escort(string suffix, Vector3 spot, int coins)
            {
                var copy = (Encounter)MemberwiseClone();
                copy.id += suffix;
                copy.position = spot;
                copy.boss = false;
                copy.rewardOverride = null;
                copy.arrival = Arrival.Standing;
                copy.attackWindup = 0;
                copy.scale = 1f;
                // A slower guard anchors the formation while the second escort closes quickly.
                bool guard = suffix.EndsWith("-1", StringComparison.Ordinal);
                copy.health = Mathf.RoundToInt(health * (boss ? .18f : .52f) * (guard ? 1.15f : .85f));
                copy.damage = Mathf.Max(2, Mathf.RoundToInt(damage * (guard ? .55f : .45f)));
                copy.speed *= guard ? .92f : 1.2f;
                copy.attackInterval *= guard ? 1.15f : .9f;
                copy.reward = guard ? AnatomicalSlot.LeftArm : AnatomicalSlot.RightLeg;
                copy.victoryGold = coins;
                return copy;
            }

            internal bool InArena(Vector3 point) =>
                arena.width <= 0f || arena.Contains(new Vector2(point.x, point.z));
        }

        [Serializable]
        public sealed class Dig
        {
            public Vector3 position;
            public BodyPartDefinition part;
            public BodyPartDefinition alternative;
            [Range(0f, 1f)] public float alternativeChance;
        }

        [Serializable]
        internal sealed class CollectiveTomb
        {
            public string id;
            public Transform lid;
            public TMPro.TMP_Text powerLabel;
            [Min(1)] public int power;
            [Min(.5f)] public float workerRadius = 2f;
            public BodyPartDefinition[] rewards;
        }

        [SerializeField] private GravediggerExploration exploration;
        [SerializeField] internal Transform firstGate;
        [SerializeField] internal Vector2[] safeBoundary;
        [SerializeField] internal Encounter[] encounters;
        [SerializeField] internal Dig[] digs;
        [SerializeField] internal Dig[] desertDigs = Array.Empty<Dig>();
        [SerializeField] internal Dig[] titanDigs = Array.Empty<Dig>();
        [SerializeField] internal Dig[] ignisDigs = Array.Empty<Dig>();
        [SerializeField] internal Dig[] forestDigs = Array.Empty<Dig>();
        public Encounter[] swampEncounters = Array.Empty<Encounter>();
        [SerializeField] internal Dig[] swampDigs = Array.Empty<Dig>();
        [SerializeField] internal GameObject gateBurst, hitBurst, soulBurst;
        [SerializeField] internal AudioSource sound;
        [SerializeField] internal AudioClip gateClip, hitClip, defeatClip;
        [SerializeField] internal AudioClip shotClip;
        [SerializeField] internal GameObject crown, ghost;
        [SerializeField] internal Transform tombLid;
        [SerializeField] internal BodyPartDefinition tombReward;
        [SerializeField, Range(1, 5)] internal int requiredWorkers = 3;
        [SerializeField, Min(0)] internal int requiredTombPower;
        [SerializeField] internal TMPro.TMP_Text tombPowerLabel;
        [SerializeField] internal CollectiveTomb massiveTomb;
        [Header("Tomb reopenings")]
        [SerializeField, Range(.01f, 1f)] internal float tombPowerStep = .20f;
        [SerializeField, Range(.01f, 1f)] internal float tombPromotionStep = .10f;
        [SerializeField] internal MonsterRigBinder rigTemplate;
        [SerializeField] internal EconomyState economy;
        [SerializeField] internal Material strikeMaterial;
        [SerializeField] internal Material contactShade;
        [SerializeField] internal Sprite boneSprite, forceSprite;
        [SerializeField] internal TMPro.TMP_FontAsset forceFont;
        [SerializeField] internal Sprite dangerIcon, bossIcon;
        [SerializeField, Min(0f)] internal float freeRecoverySeconds = 12f;
        [SerializeField, Min(1)] internal int playerHealth = 30;
        [SerializeField, Min(.1f)] internal float shovelReach = 1.5f;
        [SerializeField, Min(.6f)] internal float shovelInterval = 2f;
        [SerializeField, Min(1)] internal int shovelDamage = 3;
        [SerializeField, Min(0)] internal int recoveryPrice = 8;
        [SerializeField] internal bool offerRewardedRecovery = true;
        [SerializeField] internal bool protectBridgeFromCombat;
        [SerializeField] internal float combatSouthEdge = 23.2f;
        [SerializeField, Min(1)] internal int simultaneousArrivals = 1;
        [Header("Returning enemies")]
        [SerializeField, Min(1f)] internal float earliestReturnMinutes = 4f;
        [SerializeField, Min(1f)] internal float latestReturnMinutes = 9f;
        [SerializeField, Range(.1f, .8f)] internal float returningFraction = .4f;
        [SerializeField, Min(6f)] internal float minimumReturnDistance = 9f;
        [SerializeField, Range(0f, 1f)] internal float rematchGoldFraction = .25f;

        internal LaboratoryController Laboratory { get; set; }
        internal Vector3 GatePosition { get; private set; }
        internal bool RecoveryInReach => CreatureArmy.Horizontal(exploration.PlayerPosition - exploration.LaboratoryEntrance)
            .sqrMagnitude <= 4.2f * 4.2f;

        private void Awake()
        {
            exploration.InitializeSites();
            exploration.ConfigureStarterSites(this);
            GameObject blocker = firstGate.Find("Gate Collision").gameObject;
            GatePosition = blocker.transform.position;
            RegisterDigs(digs, 2, blocker);
            RegisterDigs(swampDigs, 3, blocker);
            RegisterDigs(desertDigs, 4, blocker);
            RegisterDigs(forestDigs, 5, blocker);
            RegisterDigs(ignisDigs, 6, blocker);
            RegisterDigs(titanDigs, 7, blocker);
        }

        private void RegisterDigs(Dig[] sites, int zone, GameObject blocker)
        {
            for (int i = 0; i < sites.Length; i++)
            {
                Dig dig = sites[i];
                var site = exploration.CreateEncounterFind($"sector{zone}/dig-{i + 1}", dig.part, dig.position, false, blocker);
                site.LootZone = zone;
            }
        }

        internal bool IsSafe(Vector3 position)
        {
            bool inside = false;
            for (int i = 0, j = safeBoundary.Length - 1; i < safeBoundary.Length; j = i++)
            {
                Vector2 a = safeBoundary[i], b = safeBoundary[j];
                if ((a.y > position.z) != (b.y > position.z) &&
                    position.x < (b.x - a.x) * (position.z - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        internal bool CanFightAt(Vector3 position) =>
            !IsSafe(position) && (!protectBridgeFromCombat || position.z >= combatSouthEdge);
    }
}
