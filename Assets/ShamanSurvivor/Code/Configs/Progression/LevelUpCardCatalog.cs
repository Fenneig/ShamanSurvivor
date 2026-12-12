using System;
using System.Collections.Generic;
using ShamanSurvivor.Shared;
using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [CreateAssetMenu(fileName = "LevelUpCardCatalog", menuName = "Shaman Survivor/UI/Level Up Card Catalog")]
    public sealed class LevelUpCardCatalog : ScriptableObject
    {
        [Serializable]
        public struct AbilityKeyEntry
        {
            public UpgradeKey Key;
            public string DisplayName;
            [TextArea]
            public string DescriptionFormat;

            public float BonusPerPick;
            [Min(1)]
            public int MaxPicks;
        }
        
        [Serializable]
        public struct PassiveEntry
        {
            public GlobalPassiveId Passive;
            public string DisplayName;
            public string KeyName;
            public Color NameColor;
            [TextArea]
            public string DescriptionFormat;
            public Sprite Icon;
            public Sprite Frame;
            public float BonusPerPick;
            [Min(1)]
            public int MaxPicks;
        }

        [Serializable]
        public sealed class EvolutionEntry
        {
            public EvolutionId Evolution;
            public string DisplayName;
            [TextArea(2, 6)] public string Description;
            public Sprite Icon;
            public Sprite Frame;
            public bool OverrideNameColor;
            public Color NameColor = Color.white;
        }

        [SerializeField] private List<AbilityCardConfig> _abilities = new();
        [SerializeField] private List<PassiveEntry> _passives = new();

        public List<AbilityCardConfig> Abilities => _abilities;

        public List<PassiveEntry> Passives => _passives;

        public bool TryGetAbility(AbilityId ability, out AbilityCardConfig result)
        {
            for (int i = 0; i < _abilities.Count; i++)
            {
                if (_abilities[i] == null || _abilities[i].Ability != ability)
                    continue;

                result = _abilities[i];
                return true;
            }

            result = default;
            return false;
        }

        public bool TryGetKey(AbilityId ability, UpgradeKey key, out AbilityKeyEntry result)
        {
            foreach (var abilityEntry in _abilities)
            {
                if (abilityEntry == null || abilityEntry.Ability != ability || abilityEntry.Keys == null)
                    continue;
                
                foreach (var keyEntry in abilityEntry.Keys)
                {
                    if (keyEntry.Key != key)
                        continue;

                    result = keyEntry;
                    return true;
                }
            }

            result = default;
            return false;
        }

        public bool TryGetPassive(GlobalPassiveId passive, out PassiveEntry result)
        {
            for (int i = 0; i < _passives.Count; i++)
            {
                if (_passives[i].Passive != passive)
                    continue;

                result = _passives[i];
                return true;
            }

            result = default;
            return false;
        }

        public bool TryGetEvolution(AbilityId ability, EvolutionId evolution, out EvolutionEntry result)
        {
            result = null;
            if (!TryGetAbility(ability, out var abilityCard) || abilityCard.Evolutions == null)
                return false;

            foreach (var entry in abilityCard.Evolutions)
            {
                if (entry == null || entry.Evolution != evolution)
                    continue;

                result = entry;
                return true;
            }

            return false;
        }
    }
}
