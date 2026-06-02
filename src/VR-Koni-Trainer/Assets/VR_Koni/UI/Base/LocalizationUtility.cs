using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace VR_Koni.Localization
{
    public static class LocalizationUtility
    {
        private const string SelectedLocaleCodeKey = "SelectedLocaleCode";
        
        public static Locale GetSystemLocale()
        {
            ILocalesProvider locales = LocalizationSettings.AvailableLocales;
            if (locales == null)
                return null;

            Locale locale = locales.GetLocale(Application.systemLanguage);
            if (locale != null)
                return locale;

            string cultureName = CultureInfo.CurrentUICulture.Name;
            locale = locales.GetLocale(cultureName);
            if (locale != null)
                return locale;

            string twoLetter = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            locale = locales.GetLocale(twoLetter);
            if (locale != null)
                return locale;

            return locales.Locales.FirstOrDefault();
        }

        public static string GetLocaleCode(Locale locale = null)
        {
            locale ??= LocalizationSettings.SelectedLocale ?? GetSystemLocale();
            return locale?.Identifier.Code ?? "en";
        }

        public static void ApplyLocale(Locale locale)
        {
            if (locale == null)
                return;

            AsyncOperationHandle initializeOperation = LocalizationSettings.InitializationOperation;
            if (initializeOperation.IsDone)
            {
                LocalizationSettings.SelectedLocale = locale;
            }
            else
            {
                initializeOperation.Completed += _ => LocalizationSettings.SelectedLocale = locale;
            }
        }
        
        public static void ApplyLocaleCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return;

            ILocalesProvider locales = LocalizationSettings.AvailableLocales;
            if (locales == null)
                return;

            Locale locale = locales.GetLocale(code);
            if (locale == null)
            {
                Debug.LogWarning($"[LocalizationUtility] Locale with code '{code}' was not found.");
                return;
            }

            ApplyLocale(locale);
        }
        
        public static void SaveSelectedLocaleCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return;

            PlayerPrefs.SetString(SelectedLocaleCodeKey, code);
            PlayerPrefs.Save();
        }

        public static string GetSavedLocaleCode()
        {
            return PlayerPrefs.GetString(SelectedLocaleCodeKey, string.Empty);
        }

        public static bool TryApplySavedLocale()
        {
            string code = GetSavedLocaleCode();

            if (string.IsNullOrWhiteSpace(code))
                return false;

            ApplyLocaleCode(code);
            return true;
        }

        public static void ApplySystemLocale()
        {
            Locale systemLocale = GetSystemLocale();
            ApplyLocale(systemLocale);
        }

        public static string GetSystemLocaleCode()
        {
            return GetLocaleCode(GetSystemLocale());
        }
    }
}

