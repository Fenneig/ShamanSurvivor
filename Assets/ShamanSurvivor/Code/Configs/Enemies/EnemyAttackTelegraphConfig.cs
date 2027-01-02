using System;
using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [Serializable]
    public struct EnemyAttackTelegraphPalette
    {
        public Color WindupOutlineColor;
        public Color WindupFillColor;
        public Color ActiveOutlineColor;
        public Color ActiveFillColor;

        public static EnemyAttackTelegraphPalette Direct => new EnemyAttackTelegraphPalette
        {
            WindupOutlineColor = new Color32(255, 89, 26, 255),
            WindupFillColor = new Color32(255, 89, 26, 71),
            ActiveOutlineColor = new Color32(255, 20, 20, 255),
            ActiveFillColor = new Color32(255, 20, 20, 115)
        };

        public static EnemyAttackTelegraphPalette Projectile => new EnemyAttackTelegraphPalette
        {
            WindupOutlineColor = new Color32(255, 203, 51, 255),
            WindupFillColor = new Color32(255, 203, 51, 71),
            ActiveOutlineColor = Color.clear,
            ActiveFillColor = Color.clear
        };

        public void GetColors(bool active, out Color outline, out Color fill)
        {
            outline = active ? ActiveOutlineColor : WindupOutlineColor;
            fill = active ? ActiveFillColor : WindupFillColor;
        }
    }

    [CreateAssetMenu(fileName = "EnemyAttackTelegraphConfig", menuName = "Shaman Survivor/Enemy Attack Telegraph Config")]
    public sealed class EnemyAttackTelegraphConfig : GameConfig
    {
        public EnemyAttackTelegraphPalette Colors = EnemyAttackTelegraphPalette.Direct;
    }
}
