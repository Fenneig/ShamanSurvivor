using ShamanSurvivor.Runtime;
using TMPro;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class RunResultsView : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _resultText;
        [SerializeField] private TMP_Text _timeText;
        [SerializeField] private TMP_Text _levelText;

        public void Show(RunPhase phase, double elapsed, int level)
        {
            if (_resultText != null)
                _resultText.text = phase switch
                {
                    RunPhase.Victory => "Победа",
                    RunPhase.Defeat => "Поражение",
                    RunPhase.Exited => "Забег прерван",
                    _ => string.Empty
                };
            int seconds = (int)System.Math.Max(0d, elapsed);
            if (_timeText != null)
                _timeText.text = $"Время: {seconds / 60:00}:{seconds % 60:00}";
            if (_levelText != null)
                _levelText.text = $"Уровень: {level}";
            if (_panel != null)
                _panel.SetActive(true);
        }

        public void Hide()
        {
            if (_panel != null)
                _panel.SetActive(false);
        }
    }
}
