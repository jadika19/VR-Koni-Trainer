using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using VR_Koni.Audio;
using VR_Koni.Core;
using VR_Koni.Core.UI;
using VR_Koni.GUI;
using Object = UnityEngine.Object;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Settings.Scripts
{
    public class MainMenuSettingsView : IMainMenuView, ISettingsView
    {
        public LocalizedString ViewName => new LocalizedString { TableReference = ProjectConstants.StringTableMainMenu, TableEntryReference = "Settings.View.Title" };
        public VisualElement RootElement { get; private set; }

        // ISettingsView events — fired to Presenter
        public event Action<float>  OnVolumeChanged;
        public event Action<string> OnLanguageCodeChanged;
        public event Action<bool>   OnHandednessChanged;
        public event Action<bool>   OnMirrorMovementToggled;

        private Slider volumeSlider;
        private AudioSourceFade volumeTestPlayer;
        private DropdownField languageSelector;
        private Button leftHandedButton;
        private Button rightHandedButton;
        private Toggle mirrorMovementControlsToggle;

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            volumeTestPlayer = Object.FindFirstObjectByType<AudioSourceFade>();
            volumeTestPlayer.SetPreviewVolume(AudioListener.volume);

            volumeSlider = rootElement.Q<Slider>("VolumeSlider");
            languageSelector = rootElement.Q<DropdownField>("LanguageDropdownSelector");
            languageSelector.choices = LocalizationSettings.AvailableLocales.Locales.Select(x => x.LocaleName).ToList();
            languageSelector.value = LocalizationSettings.SelectedLocale.LocaleName;

            leftHandedButton  = rootElement.Q<Button>("LeftHandedButton");
            rightHandedButton = rootElement.Q<Button>("RightHandedButton");

            mirrorMovementControlsToggle = rootElement.Q<Toggle>("MirrorMovementControlsToggle");
            // Initial state is pushed by SettingsPresenter.OnBind() — not read here
        }

        public void SubscribeToEvents()
        {
            volumeSlider.RegisterValueChangedCallback(VolumeSliderChanged);
            volumeSlider.RegisterCallback<MouseDownEvent>(VolumeSliderMouseDown);
            // Workaround for Unity bug: https://discussions.unity.com/t/slider-cant-manage-the-mouseupevent/870583
            volumeSlider.Q("unity-drag-container").RegisterCallback<MouseUpEvent>(VolumeSliderMouseUp);

            languageSelector.RegisterValueChangedCallback(LanguageSelectorChanged);

            leftHandedButton.RegisterCallback<ClickEvent>(OnLeftHandedClicked);
            rightHandedButton.RegisterCallback<ClickEvent>(OnRightHandedClicked);
            mirrorMovementControlsToggle.RegisterValueChangedCallback(MirrorMovementControlsToggleChanged);
        }

        public void UnsubscribeFromEvents()
        {
            volumeSlider.UnregisterValueChangedCallback(VolumeSliderChanged);
            volumeSlider.UnregisterCallback<MouseDownEvent>(VolumeSliderMouseDown);
            volumeSlider.Q("unity-drag-container").UnregisterCallback<MouseUpEvent>(VolumeSliderMouseUp);

            languageSelector.UnregisterValueChangedCallback(LanguageSelectorChanged);

            leftHandedButton.UnregisterCallback<ClickEvent>(OnLeftHandedClicked);
            rightHandedButton.UnregisterCallback<ClickEvent>(OnRightHandedClicked);
            mirrorMovementControlsToggle.UnregisterValueChangedCallback(MirrorMovementControlsToggleChanged);
        }

        public void ResetViewSelections()
        {
            volumeSlider.value = AudioListener.volume;
            languageSelector.index = LocalizationSettings.AvailableLocales.Locales.IndexOf(LocalizationSettings.SelectedLocale);
        }

        // ── ISettingsView push methods (called by Presenter) ─────────────

        public void SetVolume(float volume)
        {
            AudioListener.volume = volume;
            volumeSlider.SetValueWithoutNotify(volume);
        }

        public void SetHandedness(bool isLeftHanded) => UpdateHandednessUI(isLeftHanded);

        public void SetMirrorMovement(bool value) => mirrorMovementControlsToggle.SetValueWithoutNotify(value);

        // ── UI callbacks ─────────────────────────────────────────────────

        private void VolumeSliderChanged(ChangeEvent<float> evt)
        {
            if (Math.Abs(AudioListener.volume - evt.newValue) <= 0.01f)
            {
                evt.StopPropagation();
                return;
            }
            AudioListener.volume = evt.newValue;
            if (volumeTestPlayer != null && !volumeTestPlayer.IsPlaying)
                volumeTestPlayer.Play();
            OnVolumeChanged?.Invoke(AudioListener.volume);
        }

        private void VolumeSliderMouseDown(MouseDownEvent _) => volumeTestPlayer.Play();
        private void VolumeSliderMouseUp(MouseUpEvent _) => volumeTestPlayer.Stop();

        private void LanguageSelectorChanged(ChangeEvent<string> _)
        {
            Locale culture = LocalizationSettings.AvailableLocales.Locales[languageSelector.index];
            LocalizationSettings.SelectedLocale = culture;
            OnLanguageCodeChanged?.Invoke(culture.Identifier.Code);
        }

        private void OnLeftHandedClicked(ClickEvent _)
        {
            UpdateHandednessUI(true);
            OnHandednessChanged?.Invoke(true);
        }

        private void OnRightHandedClicked(ClickEvent _)
        {
            UpdateHandednessUI(false);
            OnHandednessChanged?.Invoke(false);
        }

        private void MirrorMovementControlsToggleChanged(ChangeEvent<bool> evt)
        {
            OnMirrorMovementToggled?.Invoke(evt.newValue);
        }

        private void UpdateHandednessUI(bool isLeftHanded)
        {
            leftHandedButton.RemoveFromClassList("selected");
            rightHandedButton.RemoveFromClassList("selected");

            if (isLeftHanded)
                leftHandedButton.AddToClassList("selected");
            else
                rightHandedButton.AddToClassList("selected");
        }
    }
}
