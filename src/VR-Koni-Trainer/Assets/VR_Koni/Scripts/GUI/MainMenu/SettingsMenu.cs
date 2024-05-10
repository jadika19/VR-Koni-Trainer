using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace VR_Koni.GUI.MainMenu
{
    public class SettingsMenu : FadingMenu
    {
        [SerializeField] private TMP_Dropdown dropdownLanguage;

        private void Start()
        {
            dropdownLanguage.onValueChanged.AddListener(SetLanguage);
        }

        private static void SetLanguage(int value)
        {
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales[value];
        }
    }
}
