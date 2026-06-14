using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;
using VContainer;
using VR_Koni.Core;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Core.UI;
using VR_Koni.Domain;
using VR_Koni.Features.DataTransfer;
using VR_Koni.OnBoarding;
using VR_Koni.UI.MainMenu.Statistics;
using VR_Koni.UI.MainMenu.Settings;
using VR_Koni.UI.Base;
using VR_Koni.UI.Components.Dialog;
using VR_Koni.UI.Components.PatientInfo;
using VR_Koni.UI.MainMenu;
using VR_Koni.UI.Views.MainMenu.SubViews.About.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Admin.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Guide.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Home.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Settings.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Tutorial.Scripts;
using VR_Koni.UI.Common.Scripts.Components.InfoHover;

namespace VR_Koni.UI.Views.MainMenu.Scripts
{
    public class MainMenuScreenManager : UIManager
    {
        private IMainMenuView[] allViews;
        private readonly MainMenuHomeView homeView = new();
        private readonly MainMenuStatisticsView statisticsView = new();
        private readonly MainMenuGuideView guideView = new();
        private readonly MainMenuSettingsView settingsView = new();
        private MainMenuAdminView adminView;
        public MainMenuAdminView AdminView => adminView;
        private readonly VersionSubView versionSubView = new();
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
        private Button startVRButton, logoutButton, quitButton, patientInfoButton;
        private TextElement viewHeader;
        
        private Dictionary<IMainMenuView, Button> viewToButtonMap;
        private MainMenuView desiredView = MainMenuView.Home;
        protected override bool RequiresExplicitInitialize => true;

        [Inject] private ISessionService session;

        private SettingsPresenter settingsPresenter;
        private StatisticsPresenter statisticsPresenter;
        private INavigationService navigationService;
        private IOnboardingFlowService onboardingFlowService;
        private ApplicationManager applicationManager;
        private IPlatformService platformService;
        private IPatientRepository patientRepository;
        private IPatientSelectionService patientSelectionService;
        private IReviewPatientSettingsRepository reviewPatientSettings;
        private IReviewAssetPathResolver reviewAssetPathResolver;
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
            IPatientRepository patientRepository,
            INavigationService navigationService,
            IOnboardingFlowService onboardingFlowService,
            ApplicationManager applicationManager,
            IPlatformService platformService,
            IPatientSelectionService patientSelectionService,
            IReviewPatientSettingsRepository reviewPatientSettings,
            IReviewAssetPathResolver reviewAssetPathResolver)
        {
            this.settingsPresenter = settingsPresenter;
            this.statisticsPresenter = statisticsPresenter;
            this.navigationService = navigationService;
            this.onboardingFlowService = onboardingFlowService;
            this.applicationManager = applicationManager;
            this.patientRepository = patientRepository;
            this.platformService = platformService;
            this.patientSelectionService = patientSelectionService;
            this.reviewPatientSettings = reviewPatientSettings;
            this.reviewAssetPathResolver = reviewAssetPathResolver;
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
            TableReference = ProjectConstants.StringTableMainMenu,
            TableEntryReference = "EnterVR.Popup.Header"
        };

        private readonly LocalizedString popupDescriptionEnterVRLocalized = new()
        {
            TableReference = ProjectConstants.StringTableMainMenu,
            TableEntryReference = "EnterVR.Popup.Description"
        };

        private readonly LocalizedString popupLeftButtonTextEnterVRLocalized = new()
        {
            TableReference = ProjectConstants.StringTableMainMenu,
            TableEntryReference = "EnterVR.Popup.CancelButton"
        };

        private readonly LocalizedString popupRightButtonTextEnterVRLocalized = new()
        {
            TableReference = ProjectConstants.StringTableMainMenu,
            TableEntryReference = "EnterVR.Popup.ConfirmButton"
        };

        private readonly LocalizedString popupCheckboxLabelEnterVRLocalized = new()
        {
            TableReference = ProjectConstants.StringTableMainMenu,
            TableEntryReference = "EnterVR.Checkbox.Label"
        };

        private readonly LocalizedString popupInfoTipEnterVRLocalized = new()
        {
            TableReference = ProjectConstants.StringTableMainMenu,
            TableEntryReference = "EnterVR.InfoTip.Text"
        };

        private readonly LocalizedString popupCheckboxLabelContinueOnboardingLocalized = new()
        {
            TableReference = ProjectConstants.StringTableMainMenu,
            TableEntryReference = "ContinueOnboarding.Checkbox.Label"
        };

#endregion

#region LocalizedStringsPatientInfo

        private readonly LocalizedString popupHeaderPatientInfoLocalized = new()
        {
            TableReference = ProjectConstants.StringTableMainMenu,
            TableEntryReference = "MainMenu.PatientInfo.Header"
        };

        private readonly LocalizedString popupDescriptionPatientInfoLocalized = new()
        {
            TableReference = ProjectConstants.StringTableMainMenu,
            TableEntryReference = "MainMenu.PatientInfo.Description"
        };

        private readonly LocalizedString popupCloseButtonPatientInfoLocalized = new()
        {
            TableReference = ProjectConstants.StringTableCommon,
            TableEntryReference = "Close"
        };

#endregion

#region LocalizedStringsLogOut

        private readonly LocalizedString popupHeaderLogOutLocalized = new()
        {
            TableReference = ProjectConstants.StringTableMainMenu,
            TableEntryReference = "Logout.Popup.Header"
        };

        private readonly LocalizedString popupDescriptionLogOutLocalized = new()
        {
            TableReference = ProjectConstants.StringTableMainMenu,
            TableEntryReference = "Logout.Popup.Description"
        };

        private readonly LocalizedString popupLeftButtonTextLogOutLocalized = new()
        {
            TableReference = ProjectConstants.StringTableMainMenu,
            TableEntryReference = "Logout.Popup.CancelButton"
        };

        private readonly LocalizedString popupRightButtonTextLogOutLocalized = new()
        {
            TableReference = ProjectConstants.StringTableMainMenu,
            TableEntryReference = "Logout.Popup.ConfirmButton"
        };

#endregion

        public void SelectInitialView()
        {
            RestoreDesiredView();
        }

        public void SetDesiredView(MainMenuView target)
        {
            desiredView = target;
            if (IsVisualTreeReady)
                RestoreDesiredView();
        }

        public void SetInitialView(MainMenuView target)
        {
            SetDesiredView(target);
        }

        public override void SetupVisualElements(VisualElement rootElement)
        {
            allViews = new IMainMenuView[]
            {
                homeView, statisticsView, guideView, settingsView, adminView, versionSubView, tutorialSubView
            };

            homeView.SetupVisualElements(rootElement.Q("MainMenuHomeView"));
            statisticsView.SetupVisualElements(rootElement.Q("MainMenuStatisticsView"));
            statisticsView.SetPatientRepository(patientRepository);
            statisticsView.SetReviewServices(reviewPatientSettings, reviewAssetPathResolver);
            guideView.SetupVisualElements(rootElement.Q("MainMenuGuideView"));
            settingsView.SetupVisualElements(rootElement.Q("MainMenuSettingsView"));
            adminView.SetupVisualElements(rootElement.Q("MainMenuAdminView"));
            versionSubView.SetupVisualElements(rootElement.Q("MainMenuAboutView"));
            tutorialSubView.SetupVisualElements(rootElement.Q("MainMenuTutorialsView"));
            
            switchHomeViewButton = rootElement.Q<Button>("HomeButton");
            switchStatisticsViewButton = rootElement.Q<Button>("StatisticsButton");
            switchGuideViewButton = rootElement.Q<Button>("GuideButton");
            switchSettingsViewButton = rootElement.Q<Button>("SettingsButton");
            switchTutorialsViewButton = rootElement.Q<Button>("TutorialsButton");
            switchAdminViewButton = rootElement.Q<Button>("AdminButton");
            switchAboutViewButton = rootElement.Q<Button>("AboutButton");
            
            userNameLabel = rootElement.Q<Label>("UserButtonLabel");
            userNameLabel.text = session?.CurrentUser?.Username ?? "";

            startVRButton = rootElement.Q<Button>("StartVRButton");
            startVRButton.SetIsVisible(platformService.CanRunOperation);
            patientInfoButton = rootElement.Q<Button>("PatientInfoButton");
            logoutButton = rootElement.Q<Button>("LogoutButton");
            quitButton = rootElement.Q<Button>("QuitButton");

            viewHeader = rootElement.Q<TextElement>("ContentName");
            
            viewToButtonMap = new Dictionary<IMainMenuView, Button>
            {
                { homeView, switchHomeViewButton },
                { statisticsView, switchStatisticsViewButton },
                { guideView, switchGuideViewButton },
                { settingsView, switchSettingsViewButton },
                { adminView, switchAdminViewButton },
                { versionSubView, switchAboutViewButton },
                { tutorialSubView, switchTutorialsViewButton },
            };

            viewsDictionary = new Dictionary<MainMenuView, IMainMenuView>
            {
                { MainMenuView.Home, homeView },
                { MainMenuView.Statistics, statisticsView },
                { MainMenuView.Guide, guideView },
                { MainMenuView.Settings, settingsView },
                { MainMenuView.Admin, adminView },
                { MainMenuView.About, versionSubView },
                { MainMenuView.Tutorials, tutorialSubView }
            };

            SetAdminButtonVisibility();
            SetStatisticsButtonVisibility();
            InitializeInfoHovers(rootElement);
        }
        
        private void InitializeInfoHovers(VisualElement root)
        {
            if (root == null) return;

            root.Query<InfoHover>().ForEach(hover =>
                                                hover.SetPlatformService(platformService)
                                           );
        }

        public override void SubscribeToEvents()
        {
            switchHomeViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, homeView);
            switchStatisticsViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, statisticsView);
            switchGuideViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, guideView);
            switchSettingsViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, settingsView);
            switchAdminViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, adminView);
            switchAboutViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, versionSubView);
            switchTutorialsViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, tutorialSubView);
            
            startVRButton.clicked += EnterVR;
            patientInfoButton.clicked += ShowPatientInfo;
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
            switchHomeViewButton?.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            switchStatisticsViewButton?.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            switchGuideViewButton?.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            switchSettingsViewButton?.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            switchTutorialsViewButton?.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            switchAdminViewButton?.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            switchAboutViewButton?.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);

            if (startVRButton    != null) startVRButton.clicked    -= EnterVR;
            if (patientInfoButton != null) patientInfoButton.clicked -= ShowPatientInfo;
            if (logoutButton     != null) logoutButton.clicked     -= Logout;
            if (quitButton       != null) quitButton.clicked       -= QuitButtonClicked;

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
            RestoreDesiredView();
        }

        private void RestoreDesiredView()
        {
            if (viewsDictionary == null) return;

            MainMenuView target = ResolveRestorableView(desiredView);
            if (!viewsDictionary.TryGetValue(target, out IMainMenuView view))
                return;

            SwitchToView(null, view);
        }

        private MainMenuView ResolveRestorableView(MainMenuView target)
        {
            if (!viewsDictionary.ContainsKey(target))
            {
                Debug.LogWarning($"[MainMenuScreenManager] Unknown target view {target}; falling back to Home.");
                desiredView = MainMenuView.Home;
                return MainMenuView.Home;
            }

            if (target == MainMenuView.Admin && !(session?.CurrentUser?.IsAdmin() ?? false))
            {
                Debug.LogWarning("[MainMenuScreenManager] Non-admin user requested Admin view; falling back to Home.");
                desiredView = MainMenuView.Home;
                return MainMenuView.Home;
            }

            return target;
        }

        private void SwitchToView(ClickEvent _, IMainMenuView selectedView)
        {
            int switchVersion = ApplySelectedView(selectedView);
            if (switchVersion == 0) return;

            UpdateViewHeaderAsync(selectedView, switchVersion);
        }

        private int ApplySelectedView(IMainMenuView selectedView)
        {
            if (selectedView?.RootElement == null || allViews == null) return 0;

            this.selectedView = selectedView;
            desiredView = ViewFor(selectedView);
            int switchVersion = ++viewSwitchVersion;

            foreach (IMainMenuView view in allViews)
                view.RootElement?.SetIsVisible(false);

            selectedView.ResetViewSelections();
            selectedView.RootElement.SetIsVisible(true);
            UpdateSidebarButtonSelection(selectedView);
            if (selectedView == statisticsView)
                statisticsPresenter?.RefreshData();

            //It is important that the statistics view is always reset to the overview. That is why this is done here.
            if (selectedView is MainMenuStatisticsView statistics)
                statistics.SwitchToOverviewSubView();

            return switchVersion;
        }

        private MainMenuView ViewFor(IMainMenuView view)
        {
            foreach ((MainMenuView key, IMainMenuView value) in viewsDictionary)
            {
                if (ReferenceEquals(value, view))
                    return key;
            }

            return MainMenuView.Home;
        }

        private async void UpdateViewHeaderAsync(IMainMenuView selectedView, int switchVersion)
        {
            try
            {
                await LocalizationSettings.InitializationOperation.Task;

                AsyncOperationHandle<string> handle = selectedView.ViewName.GetLocalizedStringAsync();
                string localizedViewName = await handle.Task;

                if (switchVersion != viewSwitchVersion || !isActiveAndEnabled)
                    return;

                viewHeader.text = localizedViewName;
            }
            catch (Exception e)
            {
                Debug.LogException( e );
            }
        }

        private void EnterVR()
        {
            User user = session?.CurrentUser;
            int onboardingProgress = onboardingFlowService.GetCurrentProgress();
            bool showCheckbox = onboardingFlowService.ShouldShowMenuChoice(onboardingProgress);
            CheckboxContent checkBoxContent = new CheckboxContent(
                popupCheckboxLabelEnterVRLocalized,
                onboardingFlowService.DefaultMenuChoice(onboardingProgress));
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
                    launchProgress = onboardingFlowService.GetLaunchProgressFromMenuChoice(onboardingProgress, checkBoxContent.Value);
                }

                onboardingFlowService.SetPendingLaunchProgress(launchProgress);
                navigationService.NavigateToOperation(
                    GetOperationNavigationContext(onboardingProgress, launchProgress));
            });
            
            RootElement.Add(dialog.Build());  
        }

        private NavigationContext GetOperationNavigationContext(
            int persistedProgress,
            int launchProgress)
        {
            if (onboardingFlowService.IsCompleted(launchProgress))
                return NavigationContext.MainMenuStartOperation;

            return onboardingFlowService.IsResumeProgress(persistedProgress)
                ? NavigationContext.MainMenuContinueOnboarding
                : NavigationContext.MainMenuStartOperationWithOnboarding;
        }

        private void ShowPatientInfo()
        {
            IPatientData patient = patientSelectionService.SelectedPatient;
            if (patient == null) return;

            (int dbMin, int dbMax) = patientSelectionService.GetCutSettings(patient.ID);
            int minDepth = dbMin != 0 ? dbMin : patient.IdealCuttingDepth.x;
            int maxDepth = dbMax != 0 ? dbMax : patient.IdealCuttingDepth.y;

            PatientInfoContent content = new PatientInfoContent(patient, minDepth, maxDepth);

            Dialog dialog = new DialogBuilder()
                .WithHeader(popupHeaderPatientInfoLocalized)
                .WithDescription(popupDescriptionPatientInfoLocalized)
                .WithPrimaryButton(popupCloseButtonPatientInfoLocalized)
                .WithContent(content)
                .Build();

            dialog.Q(null, "dialog__card")?.AddToClassList("dialog__card--wide");
            RootElement.Add(dialog);
        }

        private void Logout()
        {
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
                userNameLabel.text = session?.CurrentUser?.Username ?? "";
            SetAdminButtonVisibility();
        }

        private void QuitButtonClicked()
        {
            applicationManager.AskToQuit(RootElement);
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
            switchAdminViewButton.SetIsVisible(session?.CurrentUser?.IsAdmin() ?? false);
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
