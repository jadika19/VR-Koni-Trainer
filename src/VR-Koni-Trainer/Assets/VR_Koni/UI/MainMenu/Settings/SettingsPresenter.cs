using System;
using UnityEngine;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Core.UI;
using VR_Koni.Domain;
using VR_Koni.Localization;

namespace VR_Koni.UI.MainMenu.Settings
{
    public class SettingsPresenter : PresenterBase<ISettingsView>
    {
        private readonly ISessionService sessionService;
        private readonly IPreferencesRepository prefsRepo;

        public SettingsPresenter(ISessionService sessionService, IPreferencesRepository prefsRepo)
        {
            this.sessionService = sessionService;
            this.prefsRepo      = prefsRepo;
        }

        protected override void OnBind()
        {
            UserPreferences prefs = sessionService.CurrentUser?.Preferences;
            if (prefs != null)
            {
                View.SetVolume((float)prefs.PreferredVolume);
                View.SetMirrorMovement(prefs.MirrorMovementControls);
                View.SetHandedness(prefs.IsLeftHanded);
            }

            View.OnVolumeChanged         += HandleVolumeChanged;
            View.OnLanguageCodeChanged   += HandleLanguageChanged;
            View.OnHandednessChanged     += HandleHandednessChanged;
            View.OnMirrorMovementToggled += HandleMirrorMovementToggled;
        }

        protected override void OnUnbind()
        {
            View.OnVolumeChanged         -= HandleVolumeChanged;
            View.OnLanguageCodeChanged   -= HandleLanguageChanged;
            View.OnHandednessChanged     -= HandleHandednessChanged;
            View.OnMirrorMovementToggled -= HandleMirrorMovementToggled;
        }

        private async void HandleVolumeChanged(float volume)
        {
            try
            {
                UserPreferences prefs = sessionService.CurrentUser?.Preferences;
                if (prefs == null) return;
                prefs.PreferredVolume = volume;
                await prefsRepo.SaveAsync(sessionService.CurrentUser.Username, prefs);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SettingsPresenter] Failed to save volume: {ex}");
            }
        }

        private async void HandleLanguageChanged(string code)
        {
            try
            {
                LocalizationUtility.SaveSelectedLocaleCode(code);
                UserPreferences prefs = sessionService.CurrentUser?.Preferences;
                if (prefs == null) return;
                prefs.PreferredLanguage = code;
                await prefsRepo.SaveAsync(sessionService.CurrentUser.Username, prefs);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SettingsPresenter] Failed to save language: {ex}");
            }
        }

        private async void HandleHandednessChanged(bool isLeft)
        {
            try
            {
                UserPreferences prefs = sessionService.CurrentUser?.Preferences;
                if (prefs == null) return;
                prefs.IsLeftHanded = isLeft;
                await prefsRepo.SaveAsync(sessionService.CurrentUser.Username, prefs);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SettingsPresenter] Failed to save handedness: {ex}");
            }
        }

        private async void HandleMirrorMovementToggled(bool value)
        {
            try
            {
                UserPreferences prefs = sessionService.CurrentUser?.Preferences;
                if (prefs == null) return;
                prefs.MirrorMovementControls = value;
                await prefsRepo.SaveAsync(sessionService.CurrentUser.Username, prefs);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SettingsPresenter] Failed to save mirror movement: {ex}");
            }
        }
    }
}
