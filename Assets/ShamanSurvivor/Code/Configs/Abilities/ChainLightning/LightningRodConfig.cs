using System;
using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [Serializable]
    public sealed class LightningRodConfig
    {
        [Tooltip("0 - unlimited")]
        [Min(0)]
        public int MaxMarks = 0;

        [Tooltip("0 - unlimited")]
        [Min(0f)]
        public float ActivationRange = 0f;

        [Min(0f)]
        public float AdditionalChainDamageMultiplier = 1f;
    }
}