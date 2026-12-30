using UnityEngine;
using ShamanSurvivor.Shared;

namespace ShamanSurvivor.Configs
{
    [CreateAssetMenu(fileName = "EnemyConfig", menuName = "Shaman Survivor/Enemy Config")]
    public class EnemyConfig : GameConfig
    {
        [Header("Movement")]
        [Min(0f)]
        public float MoveSpeed = 2f;
        [Header("Body")]
        [Min(0.01f)]
        public float HitRadius = 0.35f;
        [Header("Health")]
        [Min(1f)]
        public float MaxHealth = 10f;
        [Header("Contact Damage")]
        [Min(0f)]
        public float ContactDamage = 10f;
        [Min(0.01f)]
        public float ContactDamageInterval = 1f;
        [Header("Separation")]
        [Min(0.01f)]
        public float SeparationSearchRadius = 1.25f;
        [Min(0f)]
        public float PersonalSpace = 0.05f;
        [Min(0f)]
        public float SeparationStrength = 8f;
        [Header("Experience")]
        [Min(0)]
        public int ExperienceReward = 1;

        [Header("Final Boss")]
        public bool IsFinalBoss;

        [Header("Elite")]
        public bool IsElite;
        [Min(0.01f)] public float EvolutionSpiritCollectRadius = 0.65f;

        [Header("Combat Behavior")]
        public EnemyCombatArchetype CombatArchetype = EnemyCombatArchetype.Melee;
        [Min(0f)]
        [Tooltip("Center-to-center stopping distance for ranged enemies. Clamped to an enabled attack range during baking.")]
        public float PreferredAttackDistance = 6f;

        [Header("Active Attacks")]
        public EnemyAttackConfig[] Attacks = System.Array.Empty<EnemyAttackConfig>();

        [Header("Control Diminishing Returns")]
        public bool DREnabled = true;
        [Range(0f, 1f)] public float InstantDRGain = 0.2f;
        [Min(0f)] public float ContinuousDRGainPerSecond = 0.4f;
        [Min(0f)] public float DRRecoveryDelay = 2f;
        [Min(0f)] public float DRImmunityDuration = 3f;
        [Min(0.01f)] public float DRRecoveryDuration = 4f;

        [Header("Relocation")]
        public bool RelocationEnabled = true;
        [Min(0.01f)]
        public float RelocationDistance = 30f;
        [Min(0.01f)]
        [Tooltip("Distance from the player to the new position. Must be less than Relocation Distance.")]
        public float RelocationSpawnDistance = 18f;
        [Min(0.01f)]
        [Tooltip("Minimum time between relocation attempts, including failed position searches.")]
        public float RelocationCooldown = 2f;
    }
}
