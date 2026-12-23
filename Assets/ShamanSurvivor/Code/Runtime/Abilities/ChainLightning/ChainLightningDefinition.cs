using ShamanSurvivor.Shared;
using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public struct ChainLightningDefinition : IComponentData
    {
        public AbilityId Ability;
        public float JumpRange;
        public int BaseJumps;
        public float JumpInterval;
        public int ForkFirstBranchStep;
        public int ForkBranchInterval;
        public int ForkAdditionalJumps;
        public int ForkMaxBranches;
        public float ForkDamageMultiplier;
        public float StrikeDamageMultiplier;
        public float StrikeRadius;
    }
}