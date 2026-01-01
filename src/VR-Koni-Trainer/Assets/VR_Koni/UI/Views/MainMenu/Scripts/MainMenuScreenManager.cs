using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;
using VR_Koni.GUI;
using VR_Koni.GUI.UI_Toolkit.MainMenu.Views;
using VR_Koni.UI.Common.Scripts.Helper;
using VR_Koni.UI.Common.Scripts.Popup;
using VR_Koni.UI.Views.MainMenu.SubViews.Admin.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Guide.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Home.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.About.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Settings.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.Scripts;
using VR_Koni.UserData;

namespace VR_Koni.UI.Views.MainMenu.Scripts
{
    public class MainMenuScreenManager : UIManager
    {
        private IMainMenuView[] allViews;
        private readonly MainMenuHomeView homeView = new();
        private readonly MainMenuStatisticsView statisticsView = new();
        private readonly MainMenuGuideView guideView = new();
        private readonly MainMenuSettingsView settingsView = new();
        private readonly MainMenuTutorialsView tutorialsView = new();
        private readonly MainMenuAdminView adminView = new();
        private readonly AboutSubView aboutSubView = new();

        public enum MainMenuView
        {
            Home,
            Statistics,
            Guide,
            Settings,
            Tutorials,
            Admin,
            About
        }

        private Dictionary<MainMenuView, IMainMenuView> viewsDictionary;

        private Button switchHomeViewButton;
        private Button switchStatisticsViewButton;
        private Button switchGuideViewButton;
        private Button switchSettingsViewButton;
        private Button switchTutorialsViewButton;
        private Button switchAdminViewButton;
        private Button switchAboutViewButton;
        private Label userNameLabel;
        private Button startVRButton, logoutButton, quitButton;
        private TextElement viewHeader;

        private Dictionary<IMainMenuView, Button> viewToButtonMap;
        public static MainMenuView? NextViewToSelect;

#region LocalizedStringsEnterVR

        private readonly LocalizedString popupHeaderEnterVRLocalized = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuScreenManagerEnterVRPopupHeader"
        };

        private readonly LocalizedString popupDescriptionEnterVRLocalized = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuScreenManagerEnterVRPopupDescription"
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

        private readonly LocalizedString popupCheckboxLabelEnterVRLocalized = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuScreenManagerEnterVRCheckboxLabel"
        };

        private readonly LocalizedString popupInfoTipEnterVRLocalized = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuScreenManagerEnterVRInfoTip"
        };
        
        private readonly LocalizedString popupCheckboxLabelContinueOnboardingLocalized = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuScreenManagerContinueOnboardingCheckboxLabel"
        };

#endregion

#region LocalizedStringsLogOut

        private readonly LocalizedString popupHeaderLogOutLocalized = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuScreenManagerLogOutPopupHeader"
        };

        private readonly LocalizedString popupDescriptionLogOutLocalized = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuScreenManagerLogOutPopupDescription"
        };

        private readonly LocalizedString popupLeftButtonTextLogOutLocalized = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuScreenManagerLogOutPopUpLeftButtonText"
        };

        private readonly LocalizedString popupRightButtonTextLogOutLocalized = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuScreenManagerLogOutPopUpRightButtonText"
        };

#endregion

        private void Start()
        {
            MainMenuView target = NextViewToSelect ?? MainMenuView.Home;
            SwitchToView(null, viewsDictionary[target]);
            NextViewToSelect = null;
        }

        public override void SetupVisualElements(VisualElement rootElement)
        {
            allViews = new IMainMenuView[]
            {
                homeView, statisticsView, guideView, settingsView, tutorialsView, adminView, aboutSubView
            };

            homeView.SetupVisualElements(rootElement.Q("MainMenuHomeView"));
            statisticsView.SetupVisualElements(rootElement.Q("MainMenuStatisticsView"));
            guideView.SetupVisualElements(rootElement.Q("MainMenuGuideView"));
            settingsView.SetupVisualElements(rootElement.Q("MainMenuSettingsView"));
            tutorialsView.SetupVisualElements(rootElement.Q("MainMenuTutorialsView"));
            adminView.SetupVisualElements(rootElement.Q("MainMenuAdminView"));
            aboutSubView.SetupVisualElements(rootElement.Q("MainMenuAboutView"));

            switchHomeViewButton = rootElement.Q<Button>("HomeButton");
            switchStatisticsViewButton = rootElement.Q<Button>("StatisticsButton");
            switchGuideViewButton = rootElement.Q<Button>("GuideButton");
            switchSettingsViewButton = rootElement.Q<Button>("SettingsButton");
            switchTutorialsViewButton = rootElement.Q<Button>("TutorialsButton");
            switchAdminViewButton = rootElement.Q<Button>("AdminButton");
            switchAboutViewButton = rootElement.Q<Button>("AboutButton");
            
            userNameLabel = rootElement.Q<Label>("UserButtonLabel");
            userNameLabel.text = DataManager.Instance?.CurrentUser?.Username ?? "<ERROR>";

            startVRButton = rootElement.Q<Button>("StartVRButton");
            logoutButton = rootElement.Q<Button>("LogoutButton");
            quitButton = rootElement.Q<Button>("QuitButton");

            viewHeader = rootElement.Q<TextElement>("ContentName");

            viewToButtonMap = new Dictionary<IMainMenuView, Button>
            {
                { homeView, switchHomeViewButton },
                { statisticsView, switchStatisticsViewButton },
                { guideView, switchGuideViewButton },
                { settingsView, switchSettingsViewButton },
                { tutorialsView, switchTutorialsViewButton },
                { adminView, switchAdminViewButton },
                { aboutSubView, switchAboutViewButton },
            };

            viewsDictionary = new Dictionary<MainMenuView, IMainMenuView>
            {
                { MainMenuView.Home, homeView },
                { MainMenuView.Statistics, statisticsView },
                { MainMenuView.Guide, guideView },
                { MainMenuView.Settings, settingsView },
                { MainMenuView.Tutorials, tutorialsView },
                { MainMenuView.Admin, adminView },
                { MainMenuView.About, aboutSubView }
            };

            SetAdminButtonVisibility();
            SetStatisticsButtonVisibility();
        }

        public override void SubscribeToEvents()
        {
            switchHomeViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, homeView);
            switchStatisticsViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, statisticsView);
            switchGuideViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, guideView);
            switchSettingsViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, settingsView);
            switchTutorialsViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, tutorialsView);
            switchAdminViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, adminView);
            switchAboutViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, aboutSubView);
            
            startVRButton.clicked += EnterVR;
            logoutButton.clicked += Logout;
            quitButton.clicked += QuitButtonClicked;

            foreach (IMainMenuView view in allViews)
            {
                view.SubscribeToEvents();
            }
        }

        public override void UnsubscribeFromEvents()
        {
            switchHomeViewButton.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            switchStatisticsViewButton.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            switchGuideViewButton.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            switchSettingsViewButton.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            switchTutorialsViewButton.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            switchAdminViewButton.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            switchAboutViewButton.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            
            startVRButton.clicked -= EnterVR;
            logoutButton.clicked -= Logout;
            quitButton.clicked -= QuitButtonClicked;

            foreach (IMainMenuView view in allViews)
            {
                view.UnsubscribeFromEvents();
            }
        }

        public override void ResetViewSelections()
        {
            foreach (IMainMenuView view in allViews)
            {
                view.ResetViewSelections();
            }
        }

        private async void SwitchToView(ClickEvent _, IMainMenuView selectedView)
        {
            foreach (IMainMenuView view in allViews)
            {
                view.RootElement.SetIsVisible(false);
            }

            await LocalizationSettings.InitializationOperation.Task;

            AsyncOperationHandle<string> handle = selectedView.ViewName.GetLocalizedStringAsync();
            string localizedViewName = await handle.Task;

            viewHeader.text = localizedViewName;

            selectedView.ResetViewSelections();
            selectedView.RootElement.SetIsVisible(true);
            UpdateSidebarButtonSelection(selectedView);
            
            //It is important that the statistics view is always reset to the overview. That is why this is done here.
            if (selectedView is MainMenuStatisticsView statistics)
            {
                statistics.SwitchToOverviewSubView();
            }
            
           
        }

        private void EnterVR()
        {
            User user = DataManager.Instance?.CurrentUser;
            
            //checks state of onboarding via user preferences
            int? onboardingCompleted = user?.Preferences?.IsOnboardingCompleted;


            // Popup Logik
            if (onboardingCompleted == 0 || onboardingCompleted == null)
            {
                PopupScreenManager.Instance.ShowVrPopup(
                                                        headerLocalized: popupHeaderEnterVRLocalized,
                                                        descriptionLocalized: popupDescriptionEnterVRLocalized,
                                                        leftButtonTextLocalized: popupLeftButtonTextEnterVRLocalized,
                                                        rightButtonTextLocalized: popupRightButtonTextEnterVRLocalized,
                                                        checkboxLabelLocalized: popupCheckboxLabelEnterVRLocalized,
                                                        infoTipTextLocalized: popupInfoTipEnterVRLocalized,
                                                        actionLeft: null,
                                                        checkboxDefaultValue: true, //sets checkbox to checked by default
                                                        checkboxInteractable: false, //user cannot uncheck the checkbox
                                                        actionRight: () =>
                                                        {
                                                            //since checkbox is not interactable, this will always be true
                                                            bool onboardingChecked = PopupScreenManager.Instance.popupView.CheckboxValue;

                                                            if (onboardingChecked)
                                                            {
                                                                if (user != null) user.Preferences.IsOnboardingCompleted = 1;
                                                                DataManager.Instance.WriteCurrentUserPreferences();
                                                                UnsubscribeFromEvents();
                                                                ApplicationManager.SwitchToVROperation();
                                                            }
                                                        }
                                                       );
            }
            else if (onboardingCompleted == 1 || onboardingCompleted == 2)
            {
                PopupScreenManager.Instance.ShowVrPopup(
                                                        headerLocalized: popupHeaderEnterVRLocalized,
                                                        descriptionLocalized: popupDescriptionEnterVRLocalized,
                                                        leftButtonTextLocalized: popupLeftButtonTextEnterVRLocalized,
                                                        rightButtonTextLocalized: popupRightButtonTextEnterVRLocalized,
                                                        checkboxLabelLocalized: popupCheckboxLabelEnterVRLocalized,
                                                        checkboxDefaultValue: false,
                                                        checkboxInteractable: true,
                                                        infoTipTextLocalized: popupInfoTipEnterVRLocalized,
                                                        actionLeft: null,
                                                        actionRight: () =>
                                                        {
                                                            bool onboardingChecked = PopupScreenManager.Instance.popupView.CheckboxValue;

                                                            if (onboardingChecked)
                                                            {
                                                                user.Preferences.IsOnboardingCompleted = 1;
                                                            }
                                                            else
                                                            {
                                                                user.Preferences.IsOnboardingCompleted = 2;
                                                            }

                                                            DataManager.Instance.WriteCurrentUserPreferences();
                                                            UnsubscribeFromEvents();
                                                            ApplicationManager.SwitchToVROperation();
                                                        }
                                                       );
            }
            else if(onboardingCompleted >= 10)
            {
                PopupScreenManager.Instance.ShowVrPopup(
                                                        headerLocalized: popupHeaderEnterVRLocalized,
                                                        descriptionLocalized: popupDescriptionEnterVRLocalized,
                                                        leftButtonTextLocalized:
                                                        popupLeftButtonTextEnterVRLocalized,
                                                        rightButtonTextLocalized:
                                                        popupRightButtonTextEnterVRLocalized,
                                                        checkboxLabelLocalized: popupCheckboxLabelContinueOnboardingLocalized,
                                                        checkboxDefaultValue: true,
                                                        checkboxInteractable: true,
                                                        infoTipTextLocalized: popupInfoTipEnterVRLocalized,
                                                        actionLeft: null,
                                                        actionRight: () =>
                                                        {
                                                            bool onboardingChecked = PopupScreenManager.Instance.popupView.CheckboxValue;
                                                                  
                                                            if (!onboardingChecked)
                                                            {
                                                                if (user != null) user.Preferences.IsOnboardingCompleted = 2;
                                                                DataManager.Instance.WriteCurrentUserPreferences();
                                                                UnsubscribeFromEvents();
                                                                ApplicationManager.SwitchToVROperation();
                                                            }
                                                            else
                                                            {
                                                                UnsubscribeFromEvents();
                                                                ApplicationManager.SwitchToVROperation();
                                                            }
                                                        }
                                                       );
            }
        }

        private void Logout()
        {
            PopupScreenManager.Instance.ShowStandardPopup(headerLocalized: popupHeaderLogOutLocalized,
                                                          descriptionLocalized: popupDescriptionLogOutLocalized,
                                                          leftButtonTextLocalized: popupLeftButtonTextLogOutLocalized,
                                                          actionLeft: null,
                                                          rightButtonTextLocalized: popupRightButtonTextLogOutLocalized,
                                                          actionRight: ApplicationManager.SwitchToLoginRegister);
        }

        private void QuitButtonClicked()
        {
            ApplicationManager.AskToQuit(RootElement);
        }

        /// <summary>
        /// Sets the visibility of the admin view button based on the current user's privilege.
        /// </summary>
        /// <exception cref="ArgumentNullException">
        /// Thrown when the switchAdminViewButton is null.
        /// </exception>
        private void SetAdminButtonVisibility()
        {
            if (switchAdminViewButton == null)
            {
                throw new ArgumentNullException(nameof(switchAdminViewButton),
                                                $"{nameof(switchAdminViewButton)} cannot be null.");
            }

            // Checks if User is Admin.
            // If user is admin the switchAdminViewButton is displayed otherwise hidden.
            switchAdminViewButton.SetIsVisible(DataManager.Instance?.CurrentUser?.IsAdmin() ?? false);
        }
        
        private void SetStatisticsButtonVisibility()
        {
            switchStatisticsViewButton.SetIsVisible(true);
        }

        /// <summary>
        /// Updates the sidebar button selection based on the currently selected view.
        /// This method will remove the "selected" class from all buttons and add it to the button corresponding to the selected view.
        /// </summary>
        /// <param name="selectedView"></param>
        private void UpdateSidebarButtonSelection(IMainMenuView selectedView)
        {
            foreach (IMainMenuView view in allViews)
            {
                if (viewToButtonMap.TryGetValue(view, out Button button))
                    button.RemoveFromClassList("selected");
            }

            if (viewToButtonMap.TryGetValue(selectedView, out Button selectedButton))
                selectedButton.AddToClassList("selected");
        }
    }
}
