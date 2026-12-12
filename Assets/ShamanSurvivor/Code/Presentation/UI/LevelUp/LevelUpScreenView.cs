using System;
using System.Collections.Generic;
using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ShamanSurvivor.Presentation
{
    public sealed class LevelUpScreenView : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] private GameObject _root;

        [Header("Cards")]
        [SerializeField] private GameObject _cardsContainer;
        [SerializeField] private LevelUpCardView[] _cards;

        [Header("Evolution")]
        [SerializeField] private Button _modeButton;
        [SerializeField] private TMP_Text _modeButtonLabel;
        [SerializeField] private LevelUpEvolutionView _evolutionView;

        public event Action ModeButtonClicked;
        public event Action<int> EvolutionOptionClicked;

        public int CardCount => _cards?.Length ?? 0;

        public LevelUpCardView GetCard(int index) => _cards[index];

        public void ShowCardsMode()
        {
            if (_root != null)
                _root.SetActive(true);

            _evolutionView?.Hide();

            if (_cardsContainer != null)
                _cardsContainer.SetActive(true);

            PlayShowCardsAnimation();
        }

        public void ShowEvolutionMode()
        {
            if (_root != null)
                _root.SetActive(true);

            if (_cardsContainer != null)
                _cardsContainer.SetActive(false);

            _evolutionView?.Show();
            PlayShowEvolutionAnimation();
        }

        public void SetEvolutionOptions(IReadOnlyList<AbilityEvolutionDefinition> options, LevelUpCardCatalog catalog)
        {
            _evolutionView?.SetOptions(options, catalog);
        }

        public void SetModeButton(bool visible, bool interactable, string label)
        {
            if (_modeButtonLabel != null)
                _modeButtonLabel.text = label;

            if (_modeButton == null)
                return;

            _modeButton.gameObject.SetActive(visible);
            _modeButton.interactable = visible && interactable;
        }

        public void SetCardsInteractable(bool interactable)
        {
            if (_cards == null)
                return;

            foreach (var card in _cards)
            {
                if (card != null)
                    card.SetInteractable(interactable);
            }
        }

        public void Hide()
        {
            PlayHideScreenAnimation();
            _evolutionView?.Hide();

            if (_root != null)
                _root.SetActive(false);
        }

        public void PlayShowCardsAnimation() { }
        public void PlayShowEvolutionAnimation() { }
        public void PlayHideScreenAnimation() { }

        private void Awake()
        {
            if (_modeButton != null)
                _modeButton.onClick.AddListener(NotifyModeButtonClicked);

            if (_evolutionView != null)
                _evolutionView.OptionClicked += NotifyEvolutionOptionClicked;
        }

        private void OnDestroy()
        {
            if (_modeButton != null)
                _modeButton.onClick.RemoveListener(NotifyModeButtonClicked);

            if (_evolutionView != null)
                _evolutionView.OptionClicked -= NotifyEvolutionOptionClicked;
        }

        private void NotifyModeButtonClicked() => ModeButtonClicked?.Invoke();
        private void NotifyEvolutionOptionClicked(int index) => EvolutionOptionClicked?.Invoke(index);
    }
}
