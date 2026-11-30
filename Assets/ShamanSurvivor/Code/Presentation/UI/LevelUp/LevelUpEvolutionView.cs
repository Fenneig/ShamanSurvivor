using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShamanSurvivor.Presentation
{
    public sealed class LevelUpEvolutionView : MonoBehaviour
    {
        [SerializeField] private GameObject _optionsPanel;
        [SerializeField] private Transform _optionsRoot;
        [SerializeField] private Button _optionPrefab;

        private struct OptionItem
        {
            public Button Button;
            public TMP_Text Label;
        }

        private readonly List<OptionItem> _items = new();

        public event Action<int> OptionClicked;

        public void SetOptions(IReadOnlyList<string> optionNames)
        {
            if (optionNames == null)
                throw new ArgumentNullException(nameof(optionNames));

            if (_optionPrefab == null || _optionsRoot == null)
            {
                Debug.LogError("[LevelUpEvolutionView] Assign Option Prefab and Options Root.", this);
                return;
            }

            while (_items.Count < optionNames.Count)
                CreateOption();

            for (int i = 0; i < _items.Count; i++)
            {
                OptionItem item = _items[i];
                bool visible = i < optionNames.Count;

                item.Button.gameObject.SetActive(visible);
                if (!visible)
                    continue;

                if (item.Label != null)
                    item.Label.text = optionNames[i];

                item.Button.interactable = true;
            }
        }

        private void CreateOption()
        {
            int index = _items.Count;
            Button button = Instantiate(_optionPrefab, _optionsRoot);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);

            button.onClick.AddListener(() => OptionClicked?.Invoke(index));
            button.gameObject.SetActive(false);

            _items.Add(new OptionItem
            {
                Button = button,
                Label = label
            });
        }

        public void SetOptionsInteractable(bool interactable)
        {
            for (int i = 0; i < _items.Count; i++)
                _items[i].Button.interactable = interactable;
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
    }
}
