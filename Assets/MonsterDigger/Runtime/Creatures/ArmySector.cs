using System;
using MonsterDigger.Exploration;
using Brototo.Gameplay;
using UnityEngine;

namespace MonsterDigger.Creatures
{
    [DisallowMultipleComponent]
    public sealed class ArmySector : MonoBehaviour
    {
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
            public AnatomicalSlot reward = AnatomicalSlot.Torso;
            public bool boss;
        }

        [Serializable]
        public sealed class Dig
        {
            public Vector3 position;
            public BodyPartDefinition part;
        }

        [SerializeField] private GravediggerExploration exploration;
        [SerializeField] internal Transform firstGate;
        [SerializeField] internal Vector2[] safeBoundary;
        [SerializeField] internal Encounter[] encounters;
        [SerializeField] internal Dig[] digs;
        [SerializeField] internal GameObject gateBurst, hitBurst, soulBurst;
        [SerializeField] internal AudioSource sound;
        [SerializeField] internal AudioClip gateClip, hitClip, defeatClip;
        [SerializeField] internal GameObject crown, worm, ghost;
        [SerializeField] internal Transform tombLid;
        [SerializeField] internal BodyPartDefinition tombReward;
        [SerializeField, Range(1, 5)] internal int requiredWorkers = 3;
        [SerializeField] internal MonsterRigBinder rigTemplate;
        [SerializeField] internal EconomyState economy;
        [SerializeField, Range(0, 1)] internal float wormChance = .14f;
        [SerializeField] internal Sprite dangerIcon, bossIcon;
        [SerializeField, Min(0f)] internal float freeRecoverySeconds = 12f;
        [SerializeField, Min(1)] internal int playerHealth = 30;
        [SerializeField, Min(0)] internal int recoveryPrice = 8;
        [SerializeField] internal bool offerRewardedRecovery;
        internal LaboratoryController Laboratory { get; set; }
        internal Vector3 GatePosition { get; private set; }
        internal bool RecoveryInReach => CreatureArmy.Horizontal(exploration.PlayerPosition - exploration.LaboratoryEntrance)
            .sqrMagnitude <= 4.2f * 4.2f;

        private void Awake()
        {
            exploration.InitializeSites();
            GameObject blocker = firstGate.Find("Gate Collision").gameObject;
            GatePosition = blocker.transform.position;
            for (int i = 0; i < digs.Length; i++)
                exploration.CreateEncounterFind($"sector2/dig-{i + 1}", digs[i].part, digs[i].position, false, blocker);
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
    }
}
