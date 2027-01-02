using ShamanSurvivor.Shared;
using Sirenix.OdinInspector;
using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [CreateAssetMenu(fileName = "EnemyAttackConfig", menuName = "Shaman Survivor/Enemy Attack Config")]
    public sealed class EnemyAttackConfig : GameConfig
    {
        public EnemyAttackType AttackType = EnemyAttackType.Dash;
        [Min(0f)] public float Damage = 20f;
        [Header("Range (center to center)")]
        [Min(0f)] public float MinRange = 2f;
        [Min(0f)] public float MaxRange = 5.5f;
        [Header("Timing")]
        [Min(0.01f)] public float WindupDuration = 0.8f;
        [Min(0.01f)]
        [HideIf("AttackType", EnemyAttackType.Projectile)] 
        public float ActiveDuration = 0.35f;
        [Min(0f)] public float RecoveryDuration = 0.7f;
        [Min(0f)] public float Cooldown = 3f;
        [Header("Hit area")]
        [HideIf("AttackType", EnemyAttackType.Projectile)]
        public EnemyAttackHitShape HitShape = EnemyAttackHitShape.Capsule;
        [Tooltip("X: dash travel distance or line strike length. Y: full capsule width (diameter).")]
        [HideIf("AttackType", EnemyAttackType.Projectile)]
        public Vector2 HitSize = new Vector2(6f, 1.2f);
        [Tooltip("How the telegraph fill grows during windup. Dash attacks usually use From Attacker. Stationary area attacks can use From Center.")]
        public EnemyAttackTelegraphFillMode TelegraphFillMode = EnemyAttackTelegraphFillMode.FromAttacker;
        [Header("Telegraph colors")]
        public EnemyAttackTelegraphConfig TelegraphColors;
        [Header("Projectile")]
        [Min(0.01f)] public float ProjectileSpeed = 10f;
        [Min(0.01f)] public float ProjectileRange = 12f;
        [Min(0.01f)] public float ProjectileHitRadius = 0.2f;
        public GameObject ProjectilePrefab;
        [Header("Attack selection and control")]
        [Min(0f)] public float Weight = 1f;
        public bool Interruptible = true;
    }
}
