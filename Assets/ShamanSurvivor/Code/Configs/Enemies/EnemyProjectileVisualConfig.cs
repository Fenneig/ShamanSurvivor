using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [CreateAssetMenu(fileName = "EnemyProjectileVisualConfig", menuName = "Shaman Survivor/Enemy Projectile Visual Config")]
    public sealed class EnemyProjectileVisualConfig : GameConfig
    {
        public Shader SpriteShader;
        [Range(0f, 3f)] public float Brightness = 1.25f;

        [Header("Outline")]
        public bool OutlineEnabled = true;
        public Color OutlineColor = new Color(0.12f, 0.07f, 0.09f, 1f);
        [Range(0f, 4f)] public float OutlineWidthPixels = 1f;

        [Header("Glow")]
        public bool GlowEnabled = true;
        public Color GlowColor = new Color(1f, 0.7f, 0.18f, 0.55f);
        [Range(0f, 8f)] public float GlowRadiusPixels = 3f;

        [Header("Trail")]
        public bool TrailEnabled = true;
        public Color TrailColor = new Color(1f, 0.72f, 0.3f, 0.65f);

        [Header("Sorting")]
        public string SortingLayer = "EnemyProjectiles";
        public int SortingOrder = 10;
    }
}
