using TMPro;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class RunTimerView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;

        private void Awake()
        {
            if (_label == null)
                _label = GetComponent<TMP_Text>();
        }

        public void SetTime(int totalSeconds) => 
            _label.text = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }
}