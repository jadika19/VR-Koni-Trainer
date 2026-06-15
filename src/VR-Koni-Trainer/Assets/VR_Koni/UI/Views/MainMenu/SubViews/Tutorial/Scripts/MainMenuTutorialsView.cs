using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;
using VR_Koni.GUI;
using UnityEngine.XR.OpenXR.Features.Interactions;
using VR_Koni.Core;
using VR_Koni.Core.UI;
using VR_Koni.Features.Study;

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
            TableReference = ProjectConstants.StringTableMainMenu,
            TableEntryReference = "Tutorials.View.Title"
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
            TableReference table = ProjectConstants.StringTableMainMenu;

            VrDeviceType effectiveType =
                currentDeviceType == VrDeviceType.Unknown
                    ? VrDeviceType.ValveIndex
                    : currentDeviceType;

            string prefix = effectiveType switch
            {
                VrDeviceType.ValveIndex   => "Tutorial.ValveIndex.",
                VrDeviceType.MetaQuest    => "Tutorial.MetaQuest.",
                VrDeviceType.MetaQuestPro => "Tutorial.MetaQuest.",
                VrDeviceType.Oculus       => "Tutorial.Oculus.",
                VrDeviceType.Vive         => "Tutorial.Vive.",
                _                         => "Tutorial.Generic."
            };

            mainTitleLocalized   = TryCreateLocalizedString(table, $"{prefix}MainTitle");
            descriptionLocalized = TryCreateLocalizedString(table, $"{prefix}Description");

            titleLocalized        = TryCreateLocalizedString(table, $"{prefix}HeadsetTitle");
            introLocalized        = TryCreateLocalizedString(table, $"{prefix}Intro.Text");
            hardwareTextLocalized = TryCreateLocalizedString(table, $"{prefix}Hardware.Text");
            fitTitleLocalized     = TryCreateLocalizedString(table, $"{prefix}Fit.Title");
            furtherTitleLocalized = TryCreateLocalizedString(table, $"{prefix}Further.Title");
            furtherTextLocalized  = TryCreateLocalizedString(table, $"{prefix}Further.Text");

            setupLinkTextLocalized    = TryCreateLocalizedString(table, $"{prefix}LinkSetup.Text");
            setupLinkUrlLocalized     = TryCreateLocalizedString(table, $"{prefix}LinkSetup.Url");

            hardwareLinkTextLocalized = TryCreateLocalizedString(table, $"{prefix}LinkHardware.Text");
            hardwareLinkUrlLocalized  = TryCreateLocalizedString(table, $"{prefix}LinkHardware.Url");

            labLinkTextLocalized  = TryCreateLocalizedString(table, $"{prefix}LinkLab.Text");
            labLinkUrlLocalized   = TryCreateLocalizedString(table, $"{prefix}LinkLab.Url");

            labLink2TextLocalized = TryCreateLocalizedString(table, $"{prefix}LinkLab2.Text");
            labLink2UrlLocalized  = TryCreateLocalizedString(table, $"{prefix}LinkLab2.Url");

            halfLifeTextLocalized = TryCreateLocalizedString(table, $"{prefix}HalfLife.Text");
            halfLifeUrlLocalized  = TryCreateLocalizedString(table, $"{prefix}HalfLife.Url");

            communityTextLocalized = TryCreateLocalizedString(table, $"{prefix}Community.Text");
            communityUrlLocalized  = TryCreateLocalizedString(table, $"{prefix}Community.Url");

            fitGuideTextLocalized = TryCreateLocalizedString(table, $"{prefix}FitGuide.Text");
            fitGuideUrlLocalized  = TryCreateLocalizedString(table, $"{prefix}FitGuide.Url");
        }

        private LocalizedString TryCreateLocalizedString(TableReference table, string key)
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
                {
                    StudyLogger.Log(StudyEventType.UIInteraction, $"action=tutorial_link_clicked,link={elementName}");
                    Application.OpenURL(url);
                }
            }
        }

        #endregion
    }
}
