using System;
using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [Serializable]
    public sealed class StoneWallSettings
    {
        [Min(0.01f)] public float Duration = 3f;
        [Min(0.01f)] public float WidthMultiplier = 1f;
        [Min(0.01f)] public float Thickness = 0.4f;
    }
}
