using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class SettingsMenu : BaseMenu
    {
        [SerializeField] private Slider sliderVolume;
        [SerializeField] private TMP_Dropdown dropdownLanguage;

        private void Start()
        {
            sliderVolume.onValueChanged.AddListener(SetVolume);
        }

        private void SetVolume(float value)
        {
            Debug.Log($"Volume changed {value * 100}%");
            AudioListener.volume = value;
        }
    }
}
