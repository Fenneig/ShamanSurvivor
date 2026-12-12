using System;
using System.Collections.Generic;
using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class LevelUpEvolutionView : MonoBehaviour
    {
        [SerializeField] private GameObject _optionsPanel;
        [SerializeField] private Transform _optionsRoot;
        [SerializeField] private LevelUpCardView _cardPrefab;

        private readonly List<LevelUpCardView> _cards = new();

        public event Action<int> OptionClicked;

        public void SetOptions(IReadOnlyList<AbilityEvolutionDefinition> options, LevelUpCardCatalog catalog)
        {
            if (options == null)
                throw new ArgumentNullException(nameof(options));

            if (_cardPrefab == null || _optionsRoot == null)
            {
                Debug.LogError("[LevelUpEvolutionView] Assign Card Prefab and Options Root.", this);
                foreach (var card in _cards)
                    card.Hide();
                return;
            }

            while (_cards.Count < options.Count)
                _cards.Add(Instantiate(_cardPrefab, _optionsRoot));

            for (int i = 0; i < _cards.Count; i++)
            {
                if (i >= options.Count)
                {
                    _cards[i].Hide();
                    continue;
                }

                _cards[i].BindEvolution(i, options[i], catalog, NotifyOptionClicked);
            }
        }

        public void SetOptionsInteractable(bool interactable)
        {
            foreach (var card in _cards)
                card.SetInteractable(interactable);
        }

        public void Show()
        {
            if (_optionsPanel == null)
                return;

            _optionsPanel.SetActive(true);
            PlayShowAnimation();
        }

        public void Hide()
        {
            if (_optionsPanel == null)
                return;

            PlayHideAnimation();
            _optionsPanel.SetActive(false);
        }

        public void PlayShowAnimation() { }
        public void PlayHideAnimation() { }

        private void NotifyOptionClicked(int index) => OptionClicked?.Invoke(index);
    }
}
