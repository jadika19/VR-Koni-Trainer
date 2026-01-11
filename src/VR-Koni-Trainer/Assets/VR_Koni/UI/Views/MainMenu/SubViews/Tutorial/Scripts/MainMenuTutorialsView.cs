using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;
using VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts;
using VR_Koni.GUI;
using UnityEngine.XR.OpenXR.Features.Interactions;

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
        public LocalizedString ViewName => new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuTutorialViewName"
        };

        public VisualElement RootElement { get; private set; }

        private VrDeviceType currentDeviceType;
        
        private LocalizedString mainTitleLocalized;
        private LocalizedString descriptionLocalized;

        private LocalizedString titleLocalized;
        private LocalizedString introLocalized;
        private LocalizedString hardwareTextLocalized;
        private LocalizedString furtherTitleLocalized;
        private LocalizedString furtherTextLocalized;
        private LocalizedString fitTitleLocalized;
        
        private LocalizedString setupLinkTextLocalized;
        private LocalizedString setupLinkUrlLocalized;

        private LocalizedString hardwareLinkTextLocalized;
        private LocalizedString hardwareLinkUrlLocalized;

        private LocalizedString labLinkTextLocalized;
        private LocalizedString labLinkUrlLocalized;
        
        private LocalizedString labLink2TextLocalized;
        private LocalizedString labLink2UrlLocalized;
        
        private LocalizedString halfLifeTextLocalized;
        private LocalizedString halfLifeUrlLocalized;
        
        private LocalizedString communityTextLocalized;
        private LocalizedString communityUrlLocalized;
        
        private LocalizedString fitGuideTextLocalized;
        private LocalizedString fitGuideUrlLocalized;

        #region Lifecycle

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            currentDeviceType = DetectVrDevice();
            SetupLocalization();
            ApplyTutorialContent();

            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        public void SubscribeToEvents() { }

        public void UnsubscribeFromEvents()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        public void ResetViewSelections() { }

        private void OnLocaleChanged(Locale locale)
        {
            ApplyTutorialContent();
        }

        #endregion

        #region Device Detection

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

        #endregion

        #region Localization Setup

        private void SetupLocalization()
        {
            string table = ProjectConstants.UiToolKitLocalizationTableName;

            VrDeviceType effectiveType =
                currentDeviceType == VrDeviceType.Unknown
                    ? VrDeviceType.ValveIndex
                    : currentDeviceType;

            string prefix = effectiveType switch
            {
                VrDeviceType.ValveIndex   => "MainMenuTutorialValveIndex",
                VrDeviceType.MetaQuest    => "MainMenuTutorialMetaQuest",
                VrDeviceType.MetaQuestPro => "MainMenuTutorialMetaQuest",
                VrDeviceType.Oculus       => "MainMenuTutorialOculus",
                VrDeviceType.Vive         => "MainMenuTutorialVive",
                _                         => "MainMenuTutorialGeneric"
            };

            mainTitleLocalized   = TryCreateLocalizedString(table, $"{prefix}MainTitle");
            descriptionLocalized = TryCreateLocalizedString(table, $"{prefix}Description");

            titleLocalized        = TryCreateLocalizedString(table, $"{prefix}Title");
            introLocalized        = TryCreateLocalizedString(table, $"{prefix}IntroText");
            hardwareTextLocalized = TryCreateLocalizedString(table, $"{prefix}HardwareText");
            fitTitleLocalized     = TryCreateLocalizedString(table, $"{prefix}FitTitle");
            furtherTitleLocalized = TryCreateLocalizedString(table, $"{prefix}FurtherTitle");
            furtherTextLocalized  = TryCreateLocalizedString(table, $"{prefix}FurtherText");

            setupLinkTextLocalized    = TryCreateLocalizedString(table, $"{prefix}LinkSetupText");
            setupLinkUrlLocalized     = TryCreateLocalizedString(table, $"{prefix}LinkSetupUrl");

            hardwareLinkTextLocalized = TryCreateLocalizedString(table, $"{prefix}LinkHardwareText");
            hardwareLinkUrlLocalized  = TryCreateLocalizedString(table, $"{prefix}LinkHardwareUrl");

            labLinkTextLocalized  = TryCreateLocalizedString(table, $"{prefix}LinkLabText");
            labLinkUrlLocalized   = TryCreateLocalizedString(table, $"{prefix}LinkLabUrl");

            labLink2TextLocalized = TryCreateLocalizedString(table, $"{prefix}LinkLab2Text");
            labLink2UrlLocalized  = TryCreateLocalizedString(table, $"{prefix}LinkLab2Url");

            halfLifeTextLocalized = TryCreateLocalizedString(table, $"{prefix}HalfLifeText");
            halfLifeUrlLocalized  = TryCreateLocalizedString(table, $"{prefix}HalfLifeURL");

            communityTextLocalized = TryCreateLocalizedString(table, $"{prefix}CommunityText");
            communityUrlLocalized  = TryCreateLocalizedString(table, $"{prefix}CommunityURL");

            fitGuideTextLocalized = TryCreateLocalizedString(table, $"{prefix}FitGuideText");
            fitGuideUrlLocalized  = TryCreateLocalizedString(table, $"{prefix}FitGuideUrl");
        }

        private LocalizedString TryCreateLocalizedString(string table, string key)
        {
            StringTable stringTable = LocalizationSettings.StringDatabase.GetTable(table);
            return stringTable?.GetEntry(key) != null ? new LocalizedString(table, key) : null;
        }

        #endregion

        #region Apply Content

        private void ApplyTutorialContent()
        {
            SetLabelText("MainTitle", mainTitleLocalized);
            SetLabelText("MainDescription", descriptionLocalized);

            SetLabelText("TutorialTitle", titleLocalized);
            SetLabelText("IntroText", introLocalized);

            ApplyLink("SetupLink", setupLinkTextLocalized, setupLinkUrlLocalized);
            
            SetLabelText("FitGuideText", fitTitleLocalized);
            ApplyLink("FitGuideLink", fitGuideTextLocalized, fitGuideUrlLocalized);

            SetLabelText("HardwareText", hardwareTextLocalized);
            ApplyLink("HardwareLink", hardwareLinkTextLocalized, hardwareLinkUrlLocalized);

            SetLabelText("FurtherTitle", furtherTitleLocalized);
            SetLabelText("FurtherText", furtherTextLocalized);

            ApplyLink("LabLink", labLinkTextLocalized, labLinkUrlLocalized);
            ApplyLink("LabLink2", labLink2TextLocalized, labLink2UrlLocalized);
            ApplyLink("HalfLifeLink", halfLifeTextLocalized, halfLifeUrlLocalized);
            ApplyLink("CommunityLink", communityTextLocalized, communityUrlLocalized);
        }

        private void SetLabelText(string elementName, LocalizedString localizedString)
        {
            Label label = RootElement.Q<Label>(elementName);
            if (label == null)
                return;

            if (localizedString == null)
            {
                label.style.display = DisplayStyle.None;
                return;
            }

            label.style.display = DisplayStyle.Flex;
            label.text = localizedString.GetLocalizedString() ?? "Missing Translation";
        }

        private void ApplyLink(
            string elementName,
            LocalizedString textLocalized,
            LocalizedString urlLocalized)
        {
            Label label = RootElement.Q<Label>(elementName);
            if (label == null)
                return;

            if (textLocalized == null || urlLocalized == null)
            {
                label.style.display = DisplayStyle.None;
                return;
            }

            label.style.display = DisplayStyle.Flex;
            label.text = textLocalized.GetLocalizedString() ?? "Missing Link Text";

            label.UnregisterCallback<ClickEvent>(OnLinkClicked);
            label.RegisterCallback<ClickEvent>(OnLinkClicked);

            void OnLinkClicked(ClickEvent _)
            {
                string url = urlLocalized.GetLocalizedString();
                if (!string.IsNullOrEmpty(url))
                    Application.OpenURL(url);
            }
        }

        #endregion
    }
}
