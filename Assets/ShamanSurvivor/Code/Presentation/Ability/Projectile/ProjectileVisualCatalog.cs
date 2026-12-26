using System;
using ShamanSurvivor.Shared;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    [CreateAssetMenu(menuName = "Shaman Survivor/Projectile Visual Catalog")]
    public sealed class ProjectileVisualCatalog : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public AbilityId Ability;
            public EvolutionId Evolution;
            public byte Variant;
            public ProjectileView Prefab;
        }

        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();
        public Entry[] Entries => _entries;
    }
}
