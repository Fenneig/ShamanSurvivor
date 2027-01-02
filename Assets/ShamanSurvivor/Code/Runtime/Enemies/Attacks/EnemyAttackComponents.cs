using ShamanSurvivor.Shared;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace ShamanSurvivor.Runtime
{
    public enum EnemyAttackPhase : byte { Idle, Windup, Active, Recovery }

    [InternalBufferCapacity(1)]
    public struct EnemyAttackDefinition : IBufferElementData
    {
        public EnemyAttackType AttackType;
        public float Damage;
        public float MinRange;
        public float MaxRange;
        public float WindupDuration;
        public float ActiveDuration;
        public float RecoveryDuration;
        public float Cooldown;
        public EnemyAttackHitShape HitShape;
        public float2 HitSize;
        public EnemyAttackTelegraphFillMode TelegraphFillMode;
        public UnityObjectRef<ScriptableObject> TelegraphColors;
        public float Weight;
        public bool Interruptible;
        public float ProjectileSpeed;
        public float ProjectileRange;
        public float ProjectileHitRadius;
        public UnityObjectRef<GameObject> ProjectilePrefab;
        public float Radius;
        public UnityObjectRef<GameObject> AttackVFX;
        public double NextReadyTime;
    }

    public struct EnemyAttackState : IComponentData
    {
        public EnemyAttackPhase Phase;
        public int Index;
        public float Remaining;
        public float WindupDuration;
        public float2 Start;
        public float2 TargetPosition;
        public float2 Direction;
        public float PathLength;
        public float Travelled;
        public float HitRadius;
        public EnemyAttackTelegraphFillMode TelegraphFillMode;
        public bool HitPlayer;
        public bool BlockContactThisFrame;
        public bool BlockStartThisFrame;
        public double LastSeenRelocationTime;
    }

    public static class EnemyAttackStateUtility
    {
        public static bool LocksMovement(Entity entity, ComponentLookup<EnemyAttackState> lookup)
            => lookup.HasComponent(entity) && lookup[entity].Phase != EnemyAttackPhase.Idle;

        public static bool OccupiesSlot(EnemyAttackPhase phase)
            => phase == EnemyAttackPhase.Windup || phase == EnemyAttackPhase.Active;
    }
}
