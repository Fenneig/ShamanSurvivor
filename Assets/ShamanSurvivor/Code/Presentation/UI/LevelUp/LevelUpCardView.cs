using System;
using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using ShamanSurvivor.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShamanSurvivor.Presentation
{
    public sealed class LevelUpCardView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _abilityIcon;
        [SerializeField] private Image _frame;
        [SerializeField] private TMP_Text _abilityName;
        [SerializeField] private TMP_Text _keyName;
        [SerializeField] private TMP_Text _description;
        [SerializeField] private TMP_Text _progress;

        private int _index;
        private Sprite _defaultFrame;
        private Color _defaultNameColor;
        private bool _defaultsCached;

        private Action<int> _onSelected;

        public void BindAbility(int index, in LevelUpOption option, LevelUpCardCatalog catalog, Action<int> onSelected)
        {
            ResetBinding(index, onSelected);

            if (catalog.TryGetAbility(option.Ability, out var abilityVisual))
            {
                _abilityName.text = abilityVisual.DisplayName;
                _abilityName.color = abilityVisual.NameColor;
                _abilityIcon.sprite = abilityVisual.Icon;
                _frame.sprite = abilityVisual.Frame != null ? abilityVisual.Frame : _defaultFrame;
                _abilityIcon.enabled = abilityVisual.Icon != null;
            }
            else
            {
                _abilityName.text = option.Ability.ToString();
                _abilityIcon.enabled = false;
            }

            if (catalog.TryGetKey(option.Ability, option.Key, out var keyEntry))
            {
                _keyName.text = keyEntry.DisplayName;
                _description.text = string.Format(keyEntry.DescriptionFormat, option.Bonus);
            }
            else
            {
                _keyName.text = option.Key.ToString();
                _description.text = FormatBonus(option.Key, option.Bonus);
            }

            _progress.gameObject.SetActive(true);
            _progress.text = $"{option.CurrentPicks + 1}/{option.MaxPicks}";

            SetInteractable(true);

            gameObject.SetActive(true);
        }
        
        public void BindPassive(int index, in LevelUpOption option, LevelUpCardCatalog catalog, Action<int> onSelected)
        {
            ResetBinding(index, onSelected);

            if (catalog.TryGetPassive(option.Passive, out var passiveVisual))
            {
                _abilityName.text = passiveVisual.DisplayName;
                _keyName.text = passiveVisual.KeyName;
                _abilityName.color = passiveVisual.NameColor;
                _abilityIcon.sprite = passiveVisual.Icon;
                _frame.sprite = passiveVisual.Frame != null ? passiveVisual.Frame : _defaultFrame;
                _abilityIcon.enabled = passiveVisual.Icon != null;
                _description.text = string.Format(passiveVisual.DescriptionFormat, option.Bonus);
            }
            else
            {
                _abilityName.text = option.Ability.ToString();
                _abilityIcon.enabled = false;
            }

            _progress.gameObject.SetActive(true);
            _progress.text = $"{option.CurrentPicks + 1}/{option.MaxPicks}";

            SetInteractable(true);

            gameObject.SetActive(true);
        }

        public void BindUnlockAbility(int index, LevelUpOption option, LevelUpCardCatalog catalog, Action<int> onSelected)
        {
            ResetBinding(index, onSelected);

            if (catalog.TryGetAbility(option.Ability, out var unlockAbilityVisual))
            {
                _abilityName.text = unlockAbilityVisual.DisplayName;
                _keyName.text = unlockAbilityVisual.DisplayName;
                _abilityName.color = unlockAbilityVisual.NameColor;
                _abilityIcon.sprite = unlockAbilityVisual.Icon;
                _frame.sprite = unlockAbilityVisual.Frame != null ? unlockAbilityVisual.Frame : _defaultFrame;
                _abilityIcon.enabled = unlockAbilityVisual.Icon != null;
                _description.text = string.Format(unlockAbilityVisual.UnlockDescription, option.Bonus);
            }
            else
            {
                _abilityName.text = option.Ability.ToString();
                _abilityIcon.enabled = false;
            }

            _progress.gameObject.SetActive(false);
            
            SetInteractable(true);

            gameObject.SetActive(true);
        }

        public void BindEvolution(int index, AbilityEvolutionDefinition option, LevelUpCardCatalog catalog, Action<int> onSelected)
        {
            ResetBinding(index, onSelected);
            _abilityName.text = option.Ability.ToString();
            _keyName.text = option.Evolution.ToString();
            _description.text = "Эволюция способности";

            if (catalog != null && catalog.TryGetAbility(option.Ability, out var abilityVisual))
            {
                _abilityName.text = abilityVisual.DisplayName;
                _abilityName.color = abilityVisual.NameColor;
                _abilityIcon.sprite = abilityVisual.Icon;
                _frame.sprite = abilityVisual.Frame != null ? abilityVisual.Frame : _defaultFrame;
            }

            if (catalog != null && catalog.TryGetEvolution(option.Ability, option.Evolution, out var visual))
            {
                if (!string.IsNullOrWhiteSpace(visual.DisplayName))
                    _abilityName.text = visual.DisplayName;
                if (!string.IsNullOrWhiteSpace(visual.Description))
                    _description.text = visual.Description;
                if (visual.Icon != null)
                    _abilityIcon.sprite = visual.Icon;
                if (visual.Frame != null)
                    _frame.sprite = visual.Frame;
                if (visual.OverrideNameColor)
                    _abilityName.color = visual.NameColor;
                
                _keyName.text = "Эволюция";
            }

            _abilityIcon.enabled = _abilityIcon.sprite != null;
            _progress.gameObject.SetActive(false);
            SetInteractable(true);
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void SetInteractable(bool value)
        {
            _button.interactable = value;
        }

        private void Awake()
        {
            CacheDefaults();
            _button.onClick.AddListener(HandleClick);
        }

        private void OnDestroy()
        {
            _button.onClick.RemoveListener(HandleClick);
        }

        private void CacheDefaults()
        {
            if (_defaultsCached)
                return;
            _defaultFrame = _frame.sprite;
            _defaultNameColor = _abilityName.color;
            _defaultsCached = true;
        }

        private void ResetBinding(int index, Action<int> onSelected)
        {
            CacheDefaults();
            _index = index;
            _onSelected = onSelected;
            _abilityName.text = string.Empty;
            _abilityName.color = _defaultNameColor;
            _keyName.text = string.Empty;
            _description.text = string.Empty;
            _progress.text = string.Empty;
            _abilityIcon.sprite = null;
            _abilityIcon.enabled = false;
            _frame.sprite = _defaultFrame;
        }

        private void HandleClick()
        {
            _onSelected?.Invoke(_index);
        }

        private static string FormatBonus(UpgradeKey key, float value)
        {
            return key switch
            {
                UpgradeKey.Quantity => $"+{(int)value}",
                _ => $"+{value:P0}"
            };
        }
    }
}