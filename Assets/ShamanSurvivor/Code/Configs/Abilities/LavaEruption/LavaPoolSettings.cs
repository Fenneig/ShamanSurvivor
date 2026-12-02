using System;
using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [Serializable]
    public class LavaPoolSettings
    {
        [Min(0.01f)] 
        public float PoolRadius = 1.5f;
        [Min(0.01f)] 
        public float PoolDuration = 3f;
        [Min(0.05f)]
        public float PoolTickInterval = 0.5f;
        [Min(0f)] 
        public float PoolDamagePerTick = 5f;
    }
}