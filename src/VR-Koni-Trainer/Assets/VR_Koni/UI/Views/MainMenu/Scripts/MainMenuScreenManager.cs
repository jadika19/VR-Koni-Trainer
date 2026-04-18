using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;
using VContainer;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
using VR_Koni.Features.Export;
using VR_Koni.Features.PatientSelection;
using VR_Koni.OnBoarding;
using VR_Koni.UI.MainMenu.Statistics;
using VR_Koni.UI.MainMenu.Settings;
using VR_Koni.GUI;
using VR_Koni.UI.Base;
using VR_Koni.UI.Components.Dialog;
using VR_Koni.UI.Views.MainMenu.SubViews.About.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Admin.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Guide.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Home.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Settings.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Tutorial.Scripts;
using VR_Koni.UserData;

namespace VR_Koni.UI.Views.MainMenu.Scripts
{
    public class MainMenuScreenManager : UIManager
    {
        private const string Trace = "[VRKONI_FLOW]";

        private IMainMenuView[] allViews;
        private readonly MainMenuHomeView homeView = new();
        private readonly MainMenuStatisticsView statisticsView = new();
        private readonly MainMenuGuideView guideView = new();
        private readonly MainMenuSettingsView settingsView = new();
        private MainMenuAdminView adminView;
        public MainMenuAdminView AdminView => adminView;
        private readonly AboutSubView aboutSubView = new();
        private readonly MainMenuTutorialsView tutorialSubView = new();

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
        protected override bool RequiresExplicitInitialize => true;

        [Inject] private ISessionService session;

        private SettingsPresenter settingsPresenter;
        private StatisticsPresenter statisticsPresenter;
        private INavigationService navigationService;
        private IMainMenuView selectedView;
        private int viewSwitchVersion;

        [Inject]
        public void InjectDependencies(
            SettingsPresenter settingsPresenter,
            StatisticsPresenter statisticsPresenter,
            PatientSelectionPresenter patientSelectionPresenter,
            ExportPresenter exportPresenter,
            ISessionService sessionService,
            IPreferencesRepository prefsRepo,
            IAdminSettingsRepository adminSettingsRepo,
            INavigationService navigationService)
        {
            this.settingsPresenter = settingsPresenter;
            this.statisticsPresenter = statisticsPresenter;
            this.navigationService = navigationService;
            session = sessionService;
            adminView = new MainMenuAdminView(
                exportPresenter,
                sessionService,
                prefsRepo,
                adminSettingsRepo,
                patientSelectionPresenter);
        }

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

        public void SelectInitialView()
        {
            MainMenuView target = NextViewToSelect ?? MainMenuView.Home;
            Debug.Log($"{Trace} MainMenu.SelectInitialView target={target} viewsReady={viewsDictionary != null}");
            SwitchToView(null, viewsDictionary[target]);
            NextViewToSelect = null;
        }

        public override void SetupVisualElements(VisualElement rootElement)
        {
            Debug.Log($"{Trace} MainMenu.SetupVisualElements rootNull={rootElement == null}");
            allViews = new IMainMenuView[]
            {
                homeView, statisticsView, guideView, settingsView, adminView, aboutSubView, tutorialSubView
            };

            homeView.SetupVisualElements(rootElement.Q("MainMenuHomeView"));
            statisticsView.SetupVisualElements(rootElement.Q("MainMenuStatisticsView"));
            guideView.SetupVisualElements(rootElement.Q("MainMenuGuideView"));
            settingsView.SetupVisualElements(rootElement.Q("MainMenuSettingsView"));
            adminView.SetupVisualElements(rootElement.Q("MainMenuAdminView"));
            aboutSubView.SetupVisualElements(rootElement.Q("MainMenuAboutView"));
            tutorialSubView.SetupVisualElements(rootElement.Q("MainMenuTutorialsView"));
            
            switchHomeViewButton = rootElement.Q<Button>("HomeButton");
            switchStatisticsViewButton = rootElement.Q<Button>("StatisticsButton");
            switchGuideViewButton = rootElement.Q<Button>("GuideButton");
            switchSettingsViewButton = rootElement.Q<Button>("SettingsButton");
            switchTutorialsViewButton = rootElement.Q<Button>("TutorialsButton");
            switchAdminViewButton = rootElement.Q<Button>("AdminButton");
            switchAboutViewButton = rootElement.Q<Button>("AboutButton");
            
            userNameLabel = rootElement.Q<Label>("UserButtonLabel");
            userNameLabel.text = DataManager.Instance?.CurrentUser?.Username ?? "";

            startVRButton = rootElement.Q<Button>("StartVRButton");
            logoutButton = rootElement.Q<Button>("LogoutButton");
            quitButton = rootElement.Q<Button>("QuitButton");

            viewHeader = rootElement.Q<TextElement>("ContentName");
            Debug.Log($"{Trace} MainMenu.SetupVisualElements buttons start={startVRButton != null} logout={logoutButton != null} quit={quitButton != null} header={viewHeader != null}");
            
            viewToButtonMap = new Dictionary<IMainMenuView, Button>
            {
                { homeView, switchHomeViewButton },
                { statisticsView, switchStatisticsViewButton },
                { guideView, switchGuideViewButton },
                { settingsView, switchSettingsViewButton },
                { adminView, switchAdminViewButton },
                { aboutSubView, switchAboutViewButton },
                { tutorialSubView, switchTutorialsViewButton },
            };

            viewsDictionary = new Dictionary<MainMenuView, IMainMenuView>
            {
                { MainMenuView.Home, homeView },
                { MainMenuView.Statistics, statisticsView },
                { MainMenuView.Guide, guideView },
                { MainMenuView.Settings, settingsView },
                { MainMenuView.Admin, adminView },
                { MainMenuView.About, aboutSubView },
                { MainMenuView.Tutorials, tutorialSubView }
            };

            SetAdminButtonVisibility();
            SetStatisticsButtonVisibility();
        }

        public override void SubscribeToEvents()
        {
            Debug.Log($"{Trace} MainMenu.SubscribeToEvents rootHash={RootElement?.GetHashCode() ?? 0}");
            switchHomeViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, homeView);
            switchStatisticsViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, statisticsView);
            switchGuideViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, guideView);
            switchSettingsViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, settingsView);
            switchAdminViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, adminView);
            switchAboutViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, aboutSubView);
            switchTutorialsViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, tutorialSubView);
            
            startVRButton.clicked += EnterVR;
            logoutButton.clicked += Logout;
            quitButton.clicked += QuitButtonClicked;

            foreach (IMainMenuView view in allViews)
            {
                view.SubscribeToEvents();
            }

            settingsPresenter.Bind(settingsView);
            statisticsPresenter.Bind(statisticsView);
        }

        public override void UnsubscribeFromEvents()
        {
            Debug.Log($"{Trace} MainMenu.UnsubscribeFromEvents rootHash={RootElement?.GetHashCode() ?? 0}");
            switchHomeViewButton?.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            switchStatisticsViewButton?.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            switchGuideViewButton?.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            switchSettingsViewButton?.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            switchTutorialsViewButton?.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            switchAdminViewButton?.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            switchAboutViewButton?.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);

            if (startVRButton != null) startVRButton.clicked -= EnterVR;
            if (logoutButton  != null) logoutButton.clicked  -= Logout;
            if (quitButton    != null) quitButton.clicked    -= QuitButtonClicked;

            if (allViews != null)
            {
                foreach (IMainMenuView view in allViews)
                    view.UnsubscribeFromEvents();
            }

            settingsPresenter?.Unbind();
            statisticsPresenter?.Unbind();
        }

        public override void ResetViewSelections()
        {
            foreach (IMainMenuView view in allViews)
            {
                view.ResetViewSelections();
            }
        }

        // After UIDocument rebuilds the panel, restore the last selected view.
        protected override void OnReinitialized()
        {
            Debug.Log($"{Trace} MainMenu.OnReinitialized selected={GetViewDebugName(selectedView)} viewsReady={viewsDictionary != null}");
            if (selectedView != null)
                SwitchToView(null, selectedView);
            else if (viewsDictionary != null)
                SwitchToView(null, viewsDictionary[MainMenuView.Home]);
        }

        private async void SwitchToView(ClickEvent _, IMainMenuView selectedView)
        {
            if (selectedView?.RootElement == null) return;

            this.selectedView = selectedView;
            int switchVersion = ++viewSwitchVersion;
            Debug.Log($"{Trace} MainMenu.SwitchToView begin view={GetViewDebugName(selectedView)} version={switchVersion} active={isActiveAndEnabled} rootHash={RootElement?.GetHashCode() ?? 0}");

            try
            {
                await LocalizationSettings.InitializationOperation.Task;

                AsyncOperationHandle<string> handle = selectedView.ViewName.GetLocalizedStringAsync();
                string localizedViewName = await handle.Task;

                if (switchVersion != viewSwitchVersion || !isActiveAndEnabled)
                {
                    Debug.Log($"{Trace} MainMenu.SwitchToView stale view={GetViewDebugName(selectedView)} version={switchVersion} latest={viewSwitchVersion} active={isActiveAndEnabled}");
                    return;
                }

                viewHeader.text = localizedViewName;

                foreach (IMainMenuView view in allViews)
                    view.RootElement.SetIsVisible(false);

                selectedView.ResetViewSelections();
                selectedView.RootElement.SetIsVisible(true);
                UpdateSidebarButtonSelection(selectedView);
                if (selectedView == statisticsView)
                    statisticsPresenter?.RefreshData();
            
                //It is important that the statistics view is always reset to the overview. That is why this is done here.
                if (selectedView is MainMenuStatisticsView statistics)
                    statistics.SwitchToOverviewSubView();

                Debug.Log($"{Trace} MainMenu.SwitchToView applied view={GetViewDebugName(selectedView)} version={switchVersion}");
            }
            catch (Exception e)
            {
                Debug.LogException( e );
            }
        }

        private void EnterVR()
        {
            Debug.Log($"{Trace} MainMenu.EnterVR");
            
            User user = session?.CurrentUser ?? DataManager.Instance?.CurrentUser;
            
            
            // onboarding: >=10 means user left onboarding unfinished, continue were paused
            //checks state of onboarding via user preferences
            int onboardingProgress = user?.Preferences?.IsOnboardingCompleted ?? OnboardingProgress.NotStarted;
            bool showCheckbox = OnboardingProgress.ShouldShowMenuChoice(onboardingProgress);
            CheckboxContent checkBoxContent = new CheckboxContent(
                popupCheckboxLabelEnterVRLocalized,
                OnboardingProgress.DefaultMenuChoice(onboardingProgress));
            DialogBuilder dialog = new DialogBuilder()
                                   .WithHeader(popupHeaderEnterVRLocalized)
                                   .WithDescription(popupDescriptionEnterVRLocalized)
                                   .WithPrimaryButton(popupRightButtonTextEnterVRLocalized)
                                   .WithSecondaryButton();
            if (showCheckbox)
                dialog.WithContent(checkBoxContent);

            dialog.OnClose(confirmed =>
            {
                if (!confirmed) return;
                int launchProgress = onboardingProgress;
                if (showCheckbox && user != null)
                {
                    launchProgress = OnboardingProgress.FromMenuChoice(onboardingProgress, checkBoxContent.Value);
                }

                OnboardingProgress.SetPendingLaunchProgress(launchProgress);
                navigationService.NavigateToOperation();
            });
            
            RootElement.Add(dialog.Build());  
        }

        private void Logout()
        {
            Debug.Log($"{Trace} MainMenu.Logout clicked");
            Dialog dialog = new DialogBuilder()
                            .WithHeader(popupHeaderLogOutLocalized)
                            .WithDescription(popupDescriptionLogOutLocalized)
                            .WithPrimaryButton(popupRightButtonTextLogOutLocalized)
                            .WithSecondaryButton()
                            .OnClose(confirmed =>
                            {
                                if (confirmed) session.Logout();
                            })
                            .Build();
            RootElement.Add(dialog);
        }

        /// <summary>
        /// Updates the username label and admin button after login or when returning from VR.
        /// Called by ConsultationRoomEntryPoint whenever the main menu becomes visible.
        /// </summary>
        public void RefreshUserDisplay()
        {
            if (userNameLabel != null)
                userNameLabel.text = DataManager.Instance?.CurrentUser?.Username ?? "";
            SetAdminButtonVisibility();
        }

        private void QuitButtonClicked()
        {
            Debug.Log($"{Trace} MainMenu.Quit clicked");
            ApplicationManager.AskToQuit(RootElement);
        }

        private string GetViewDebugName(IMainMenuView view)
        {
            if (view == null) return "null";
            if (view == homeView) return nameof(homeView);
            if (view == statisticsView) return nameof(statisticsView);
            if (view == guideView) return nameof(guideView);
            if (view == settingsView) return nameof(settingsView);
            if (view == adminView) return nameof(adminView);
            if (view == aboutSubView) return nameof(aboutSubView);
            if (view == tutorialSubView) return nameof(tutorialSubView);
            return view.GetType().Name;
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
