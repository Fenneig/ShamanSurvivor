using TMPro;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    [RequireComponent(typeof(TextMeshProUGUI))]
    public sealed class RunTimerView : MonoBehaviour
    {
        private TMP_Text _label;

        private void Awake() => _label = GetComponent<TMP_Text>();

        public void SetTime(int totalSeconds)
        {
            if (_label == null)
                _label = GetComponent<TMP_Text>();

            _label.text = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
        }
    }
}
