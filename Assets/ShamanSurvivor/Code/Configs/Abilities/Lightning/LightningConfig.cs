using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [CreateAssetMenu(fileName = "LightningConfig", menuName = "Shaman Survivor/Abilities/Lightning")]
    public class LightningConfig : ProjectileAbilityConfig
    {
        [Header("Evolutions: ")]
        public LightningVolleySettings LightningVolley;
        public LightningEvolutionSettings Evolutions = new();
    }
}
