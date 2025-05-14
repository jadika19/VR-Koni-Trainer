using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using VR_Koni.Audio;
using VR_Koni.GUI.UI_Toolkit.Popup;
using VR_Koni.GUI.UI_Toolkit.Helper;
using VR_Koni.UserData;
using Object = UnityEngine.Object;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views
{
    public class MainMenuSettingsView : IMainMenuView
    {
        public LocalizedString ViewName => new LocalizedString { TableReference =  ProjectConstants.UiToolKitLocalizationTableName, TableEntryReference = "MainMenuSettingsViewName" };
        public VisualElement RootElement { get; private set; }
        private Slider volumeSlider;
        private AudioSourceFade volumeTestPlayer;
        private DropdownField languageSelector;
        private Button leftHandedButton;
        private Button rightHandedButton;
        private Toggle mirrorMovementControlsToggle;
        private Button headsetCalibrationButton;
        
#region LocalizedStringsEnterHeadsetCalibrationVR

        private readonly LocalizedString popupHeaderEnterHeadsetCalibrationVRLocalized = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuScreenManagerEnterHeadsetCalibrationVRPopupHeader" //to change
        };

        private readonly LocalizedString popupDescriptionEnterHeadsetCalibrationVRLocalized = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuScreenManagerEnterHeadsetCalibrationVRPopupDescription" //to change
        };

        private readonly LocalizedString popupLeftButtonTextEnterVRLocalized = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuScreenManagerEnterVRPopUpLeftButtonText"
        };

        private readonly LocalizedString popupRightButtonTextEnterVRLocalized = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuScreenManagerEnterVRPopUpRightButtonText"
        };

#endregion

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            volumeTestPlayer = Object.FindObjectOfType<AudioSourceFade>();

            volumeSlider = rootElement.Q<Slider>("VolumeSlider");
            languageSelector = rootElement.Q<DropdownField>("LanguageDropdownSelector");
            languageSelector.choices = LocalizationSettings.AvailableLocales.Locales.Select(x => x.LocaleName).ToList();
            languageSelector.value = LocalizationSettings.SelectedLocale.LocaleName;
            
            leftHandedButton = rootElement.Q<Button>("LeftHandedButton");
            rightHandedButton = rootElement.Q<Button>("RightHandedButton");
            mirrorMovementControlsToggle = rootElement.Q<Toggle>("MirrorMovementControlsToggle");
            
            // initialize the handedness/controllerMirrorToggle buttons
            if (DataManager.Instance.CurrentUser == null) return;
            bool isLeftHanded = DataManager.Instance.CurrentUser.Preferences.IsLeftHanded;
            mirrorMovementControlsToggle.value = DataManager.Instance.CurrentUser.Preferences.MirrorMovementControls;
            UpdateHandednessUI(isLeftHanded);
            
            headsetCalibrationButton = rootElement.Q<Button>("HeadsetCalibrationButton");
        }

        public void SubscribeToEvents()
        {
            volumeSlider.RegisterValueChangedCallback(VolumeSliderChanged);
            volumeSlider.RegisterCallback<MouseDownEvent>(VolumeSliderMouseDown);  //TODO: Currently this is no longer working, reason unknown, it used to work like a day ago

            // This is a workaround for a unity bug, see https://discussions.unity.com/t/slider-cant-manage-the-mouseupevent/870583
            // TODO: Check if this is still needed after unity version upgrade
            volumeSlider.Q("unity-drag-container").RegisterCallback<MouseUpEvent>(VolumeSliderMouseUp);

            languageSelector.RegisterValueChangedCallback(LanguageSelectorChanged);

            leftHandedButton.RegisterCallback<ClickEvent>(_ => HandednessButtonClicked(true));
            rightHandedButton.RegisterCallback<ClickEvent>(_ => HandednessButtonClicked(false));
            mirrorMovementControlsToggle.RegisterValueChangedCallback(MirrorMovementControlsToggleClicked);
            
            headsetCalibrationButton.clicked += EnterHeadsetCalibrationVR;
        }

        public void UnsubscribeFromEvents()
        {
            volumeSlider.UnregisterValueChangedCallback(VolumeSliderChanged);
            volumeSlider.UnregisterCallback<MouseDownEvent>(VolumeSliderMouseDown);
            volumeSlider.Q("unity-drag-container").UnregisterCallback<MouseUpEvent>(VolumeSliderMouseUp);

            languageSelector.UnregisterValueChangedCallback(LanguageSelectorChanged);
            
            leftHandedButton.UnregisterCallback<ClickEvent>(_ => HandednessButtonClicked(true));
            rightHandedButton.UnregisterCallback<ClickEvent>(_ => HandednessButtonClicked(false));
            mirrorMovementControlsToggle.UnregisterValueChangedCallback(MirrorMovementControlsToggleClicked);
            
            headsetCalibrationButton.clicked -= EnterHeadsetCalibrationVR;
        }

        public void ResetViewSelections()
        {
            volumeSlider.value = AudioListener.volume;
            languageSelector.index = LocalizationSettings.AvailableLocales.Locales.IndexOf(LocalizationSettings.SelectedLocale);
        }

        private void VolumeSliderChanged(ChangeEvent<float> evt)
        {
            if (Math.Abs(AudioListener.volume - evt.newValue) <= 0.01f) // Only update if change is visible to the user
            {
                evt.StopPropagation();
                return;
            }
            AudioListener.volume = volumeSlider.value;

            if (DataManager.Instance.CurrentUser == null
                || DataManager.Instance.CurrentUser.Privileges == User.UserPrivileges.Guest)
            {
                Debug.Log("Failed to update DB. No User preference update for guests");
                return;
            }
            DataManager.Instance.CurrentUser.Preferences.PreferredVolume = AudioListener.volume;
            DataManager.Instance.WriteOrUpdateUserPreferences();
        }

        private void VolumeSliderMouseDown(MouseDownEvent _) => volumeTestPlayer.Play();

        private void VolumeSliderMouseUp(MouseUpEvent _) => volumeTestPlayer.Stop();

        private void LanguageSelectorChanged(ChangeEvent<string> _)
        {
            Locale culture = LocalizationSettings.AvailableLocales.Locales[languageSelector.index];
            //CultureInfo.CurrentCulture = culture.Identifier.CultureInfo; //this line is dangerous sine changing current culture can break other parts of the application
            LocalizationSettings.SelectedLocale = culture;

            if (DataManager.Instance.CurrentUser == null
                || DataManager.Instance.CurrentUser.Privileges == User.UserPrivileges.Guest)
            {
                Debug.Log("Failed to update DB. No User preference update for guests");
                return;
            }
            DataManager.Instance.CurrentUser.Preferences.PreferredLanguage = culture.Identifier.Code;
            DataManager.Instance.WriteOrUpdateUserPreferences();
        }
        
        private void HandednessButtonClicked(bool isLeftHanded)
        {
            UpdateHandednessUI(isLeftHanded);

            if (DataManager.Instance.CurrentUser == null)
            {
                Debug.Log("Failed update User Preferences. No current User");
                return;
            }

            // update the handedness in the user preferences
            DataManager.Instance.CurrentUser.Preferences.IsLeftHanded = isLeftHanded;

            if (DataManager.Instance.CurrentUser.Privileges == User.UserPrivileges.Guest)
            {
                Debug.Log("Failed to update DB. No User preference update for guests");
                return;
            }
            
            DataManager.Instance.WriteOrUpdateUserPreferences();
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

        private void MirrorMovementControlsToggleClicked(ChangeEvent<bool> evt)
        {
            if (DataManager.Instance.CurrentUser == null)
            {
                Debug.Log("Failed update User Preferences. No current User");
                return;
            }

            DataManager.Instance.CurrentUser.Preferences.MirrorMovementControls = evt.newValue;

            if (DataManager.Instance.CurrentUser.Privileges == User.UserPrivileges.Guest)
            {
                Debug.Log("Failed to update DB. No User preference update for guests");
                return;
            }

            DataManager.Instance.WriteOrUpdateUserPreferences();
        }
        
        private void EnterHeadsetCalibrationVR()
        { 
            PopupScreenManager.Show(headerLocalized: popupHeaderEnterHeadsetCalibrationVRLocalized,
                                  descriptionLocalized: popupDescriptionEnterHeadsetCalibrationVRLocalized,
                                  leftButtonTextLocalized: popupLeftButtonTextEnterVRLocalized,
                                  actionLeft: null,
                                  rightButtonTextLocalized: popupRightButtonTextEnterVRLocalized,
                                  actionRight: () =>
                                  {
                                      UnsubscribeFromEvents(); // So no button can be pressed while loading
                                      ApplicationManager.SwitchToVRCalibration();
                                  });
        }
    }
}
