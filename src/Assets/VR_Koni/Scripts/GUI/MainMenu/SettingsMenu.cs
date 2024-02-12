using System;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace VR_Koni
{
    public class SettingsMenu : BaseMenu
    {
        [SerializeField] private TMP_Dropdown dropdownLanguage;

        private void Start()
        {
            dropdownLanguage.onValueChanged.AddListener(setLanguage);
        }

        private void setLanguage(int value)
        {
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales[value];
        }
    }
}
