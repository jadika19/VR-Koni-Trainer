using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts;
using VR_Koni.GUI;
using UnityEngine.InputSystem;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.Localization.Settings;
using System;
using System.Text;
using UnityEngine.Localization.Tables;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Tutorial.Scripts
{
    public enum VrDeviceType
    {
        Unknown,
        ValveIndex,
        MetaQuest,
        MetaQuestPro,
        Oculus,
        Vive
    }

    public class MainMenuTutorialsView : IMainMenuView
    {
        public LocalizedString ViewName => new LocalizedString
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuTutorialViewName"
        };

        public VisualElement RootElement { get; private set; }

        private VrDeviceType currentDeviceType;

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            currentDeviceType = DetectVrDevice();
            ApplyTutorialContent();
            
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        private static VrDeviceType DetectVrDevice()
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                switch (device)
                {
                    case ValveIndexControllerProfile.ValveIndexController:
                        return VrDeviceType.ValveIndex;
                    case MetaQuestTouchPlusControllerProfile.QuestTouchPlusController:
                        return VrDeviceType.MetaQuest;
                    case MetaQuestTouchProControllerProfile.QuestProTouchController:
                        return VrDeviceType.MetaQuestPro;
                    case OculusTouchControllerProfile.OculusTouchController:
                        return VrDeviceType.Oculus;
                    case HTCViveControllerProfile.ViveController:
                        return VrDeviceType.Vive;
                }
            }
            return VrDeviceType.Unknown;
        }

        public void UnsubscribeFromEvents()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        public void ResetViewSelections()
        {
        }

        private void OnLocaleChanged(Locale newLocale)
        {
            ApplyTutorialContent();
        }
        
        public void SubscribeToEvents()
        {
        }

        private void ApplyTutorialContent()
        {
            Label titleLabel       = RootElement.Q<Label>("TutorialTitle");
            Label descriptionLabel = RootElement.Q<Label>("TutorialDescription");
            Label linkLabel        = RootElement.Q<Label>("TutorialLinkLabel");

            string tableName = ProjectConstants.UiToolKitLocalizationTableName;
            
            VrDeviceType effectiveType = currentDeviceType == VrDeviceType.Unknown
                ? VrDeviceType.ValveIndex
                : currentDeviceType;

            string prefix = effectiveType switch
            {
                VrDeviceType.ValveIndex    => "MainMenuTutorialValveIndex",
                VrDeviceType.MetaQuest     => "MainMenuTutorialMetaQuest",
                VrDeviceType.MetaQuestPro  => "MainMenuTutorialMetaQuest",
                VrDeviceType.Oculus        => "MainMenuTutorialOculus",
                VrDeviceType.Vive          => "MainMenuTutorialVive",
                _                          => "MainMenuTutorialGeneric"
            };

            if (string.IsNullOrEmpty(prefix))
                return;

            if (titleLabel != null)
            {
                LocalizedString title = new LocalizedString(tableName, $"{prefix}Title");
                titleLabel.text = title.GetLocalizedString();
            }

            if (descriptionLabel != null)
            {
                LocalizedString description = new LocalizedString(tableName, $"{prefix}Description");
                descriptionLabel.text = description.GetLocalizedString();
            }

            if (linkLabel != null)
            {
                LocalizedString link = new LocalizedString(tableName, $"{prefix}Link");
                linkLabel.text = link.GetLocalizedString();
            }
        }
    }
}
