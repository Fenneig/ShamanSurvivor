using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [CreateAssetMenu(fileName = "Chain Lightning Config", menuName = "Shaman Survivor/Abilities/Chain Lightning")]
    public class ChainLightningConfig : AbilityConfig
    {
        [Min(0f)] public float JumpRange = 4f;
        [Min(0)] public int BaseJumps = 2;
        [Min(0.001f)] public float JumpInterval = 0.035f;
        
        [Header("Evolutions:")]
        public LightningRodConfig LightningRod;
        [Min(1)] public int ForkFirstBranchStep = 1;
        [Min(1)] public int ForkBranchInterval = 2;
        [Range(0, 32)] public int ForkAdditionalJumps = 0;
        [Range(1, 8)] public int ForkMaxBranches = 8;
        [Min(0f)] public float ForkDamageMultiplier = 1f;
        [Min(0f)] public float StrikeDamageMultiplier = 3f;
        [Min(0f)] public float StrikeRadius = 2.5f;
    }
}