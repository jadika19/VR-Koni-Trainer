using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Core.UI;
using VR_Koni.Domain;
using VR_Koni.Features.DataTransfer;
using VR_Koni.Features.DataTransfer.Data.Upload;
using VR_Koni.Features.DataTransfer.Providers.Nextcloud;
using VR_Koni.GUI;
using VR_Koni.UI.Base;
using VR_Koni.UI.Components.ToggleFailureCriteria;
using VR_Koni.UI.MainMenu;
using VR_Koni.UI.MainMenu.ReviewSources;
using VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.PatientSelection.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.ReviewSources.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.NextcloudImport.Scripts;
using static VR_Koni.UI.Base.LocalizationHelper;


namespace VR_Koni.UI.Views.MainMenu.SubViews.Admin.Scripts
{
    /// <summary>
    /// Admin view in the main menu.
    /// Implements IUIView (the project's presenter pattern).
    ///
    /// Delegates feature logic to:
    ///   - ExportPresenter → export/upload dialog flow
    ///   - PatientSelectionSubView → patient selection (future: PatientLifetimeScope)
    ///   - ReviewDataSourceSelectorSubView → review source selection
    ///
    /// This class only manages:
    ///   - Upload provider selection (dropdown, fields, ready state)
    ///   - Export/Upload button wiring (delegates to ExportPresenter)
    ///   - Patient tab setup
    ///   - Review Source selection tab setup
    ///
    /// Refactored from 704 lines → ~170 lines.
    /// </summary>
    public class MainMenuAdminView : IMainMenuView
    {
        public LocalizedString ViewName => L("Admin.View.Title", ProjectConstants.StringTableMainMenu);
        public VisualElement RootElement { get; private set; }

        // ─── Injected dependencies ──────────────────────────────────────
        private readonly ExportPresenter exportPresenter;
        private readonly ISessionService sessionService;
        private readonly IPreferencesRepository preferencesRepository;
        private readonly IAdminSettingsRepository adminSettingsRepo;
        private readonly PatientSelectionPresenter patientSelectionPresenter;
        private readonly IPlatformService platformService;
        private readonly NextcloudImportPresenter nextcloudImportPresenter;
        private readonly ReviewDataSourceSelectorPresenter reviewDataSourceSelectorPresenter;

        // ─── Export / Upload ────────────────────────────────────────────
        private VisualElement dialogLayer;

        // ─── Upload provider selection ──────────────────────────────────
        private DropdownField providerDropdown;
        private VisualElement providerFieldsContainer;
        private Label statusLabel;

        private readonly Dictionary<string, ProviderEntry> availableProviders = new();
        private ProviderEntry currentProviderEntry;

        private readonly struct ProviderEntry
        {
            public ProviderEntry(
                IUploadProvider transport,
                NextcloudPublicShareProviderUiController uiController)
            {
                Transport = transport;
                UiController = uiController;
            }

            public IUploadProvider Transport { get; }
            public NextcloudPublicShareProviderUiController UiController { get; }
        }

        public MainMenuAdminView(
            ExportPresenter exportPresenter,
            ISessionService sessionService,
            IPreferencesRepository preferencesRepository,
            IAdminSettingsRepository adminSettingsRepo,
            PatientSelectionPresenter patientSelectionPresenter,
            IPlatformService platformService,
            NextcloudImportPresenter nextcloudImportPresenter,
            ReviewDataSourceSelectorPresenter reviewDataSourceSelectorPresenter)
        {
            this.exportPresenter = exportPresenter;
            this.sessionService = sessionService;
            this.preferencesRepository = preferencesRepository;
            this.adminSettingsRepo = adminSettingsRepo;
            this.patientSelectionPresenter = patientSelectionPresenter;
            this.platformService = platformService;
            this.nextcloudImportPresenter = nextcloudImportPresenter;
            this.reviewDataSourceSelectorPresenter = reviewDataSourceSelectorPresenter;
        }

        // ═════════════════════════════════════════════════════════════════
        //  IUIView
        // ═════════════════════════════════════════════════════════════════

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            // ── Dialog layer (UIDocument root for overlay dialogs) ───────
            UIDocument uiDoc = Object.FindFirstObjectByType<UIDocument>();
            dialogLayer = uiDoc.rootVisualElement;
            
            bool isTablet = (platformService != null && platformService.ThemeClass == "platform-tablet");
            FilterTabsBasedOnDevice();

            // ── Export / Upload ─────────────────────────────────────────
            exportPresenter.Setup(rootElement, dialogLayer);

            // ── Upload provider UI ──────────────────────────────────────
            providerDropdown = rootElement.Q<DropdownField>("ProviderDropdown");
            providerFieldsContainer = rootElement.Q<VisualElement>("ProviderFieldsContainer");
            statusLabel = rootElement.Q<Label>("StatusLabel");

            RegisterProviders();

            if (providerDropdown != null)
            {
                providerDropdown.choices = new List<string>(availableProviders.Keys);
            }

            // ── Failure criteria toggles ────────────────────────────────
            ToggleFailureCriteria toggleFailureCriteria = rootElement.Q<ToggleFailureCriteria>();
            if (toggleFailureCriteria != null)
            {
                string username = sessionService.CurrentUser?.Username;
                if (username != null)
                {
                    AdminOperationSettings adminSettings = adminSettingsRepo.GetForUser(username);
                    toggleFailureCriteria.Initialize(
                        adminSettings,
                        () => adminSettingsRepo.Save(username, adminSettings));
                }
            }

            // ── Patient Selection ───────────────────────────────────────
            if (isTablet == false) 
                SetupPatientTab();

            // ── Nextcloud Import ────────────────────────────────────────
            SetupNextcloudImportTab();

            // ── Data Sources ────────────────────────────────────────────
            SetupDataSourcesTab();
        }

        public void SubscribeToEvents()
        {
            providerDropdown?.RegisterValueChangedCallback(OnProviderChanged);

            if (PatientSelectionSubView != null)
                patientSelectionPresenter?.Bind(PatientSelectionSubView);

            if (NextcloudImportSubView != null)
                nextcloudImportPresenter?.Bind(NextcloudImportSubView);

            if (ReviewDataSourceSelectorSubView != null)
                reviewDataSourceSelectorPresenter?.Bind(ReviewDataSourceSelectorSubView);
        }

        public void UnsubscribeFromEvents()
        {
            patientSelectionPresenter?.Unbind();
            nextcloudImportPresenter?.Unbind();
            reviewDataSourceSelectorPresenter?.Unbind();
            if (providerDropdown != null)
                providerDropdown.UnregisterValueChangedCallback(OnProviderChanged);

            currentProviderEntry.UiController?.Unbind();
            currentProviderEntry = default;
            exportPresenter?.OnProviderChanged(null);
        }

        public void ResetViewSelections()
        {
            if (providerDropdown != null)
                providerDropdown.SetValueWithoutNotify(null);

            currentProviderEntry.UiController?.Unbind();
            currentProviderEntry = default;
            providerFieldsContainer?.Clear();
            exportPresenter?.OnProviderChanged(null);

            if (statusLabel != null)
                statusLabel.text = "";

            // Show default provider UI but disable it
            foreach (KeyValuePair<string, ProviderEntry> kvp in availableProviders)
            {
                kvp.Value.UiController?.Bind(providerFieldsContainer);
                providerFieldsContainer.SetEnabled(false);
                break;
            }
        }

        // ═════════════════════════════════════════════════════════════════
        //  Provider management
        // ═════════════════════════════════════════════════════════════════

        private void RegisterProviders()
        {
            availableProviders.Clear();

            NextcloudPublicShareProvider nextcloudProvider = new();
            LocalizedString displayNameLocalized = new()
            {
                TableReference = ProjectConstants.StringTableExport,
                TableEntryReference = "NextcloudDisplayName"
            };

            string displayName = displayNameLocalized.GetLocalizedString() ?? "Nextcloud";
            NextcloudPublicShareProviderUiController uiController = new(
                nextcloudProvider,
                preferencesRepository,
                sessionService.CurrentUser);

            uiController.OnUrlValidationStateChanged += isValid =>
            {
                if (isValid)
                    nextcloudImportPresenter?.FetchPackages();
                else
                    nextcloudImportPresenter?.ClearPackages();
            };

            availableProviders.Add(displayName, new ProviderEntry(nextcloudProvider, uiController));
        }

        private void OnProviderChanged(ChangeEvent<string> evt)
        {
            currentProviderEntry.UiController?.Unbind();
            currentProviderEntry = default;
            providerFieldsContainer?.Clear();
            if (statusLabel != null)
                statusLabel.text = "";

            if (string.IsNullOrEmpty(evt.newValue))
            {
                foreach (KeyValuePair<string, ProviderEntry> kvp in availableProviders)
                {
                    kvp.Value.UiController?.Bind(providerFieldsContainer);
                    providerFieldsContainer.SetEnabled(false);
                    break;
                }
                exportPresenter?.OnProviderChanged(null);
                return;
            }

            if (availableProviders.TryGetValue(evt.newValue, out ProviderEntry provider))
            {
                currentProviderEntry = provider;
                provider.UiController?.Bind(providerFieldsContainer);
                providerFieldsContainer.SetEnabled(true);
                exportPresenter?.OnProviderChanged(provider.Transport);
            }
        }

        // ═════════════════════════════════════════════════════════════════
        //  Tabs setup
        // ═════════════════════════════════════════════════════════════════

        public PatientSelectionSubView PatientSelectionSubView { get; private set; }

        private void SetupPatientTab()
        {
            VisualElement patientRoot =
                RootElement.Q<VisualElement>("MainMenuAdminSubViewPatientSelectionSubView");

            if (patientRoot == null)
            {
                Debug.LogError("PatientSelection Root not found");
                return;
            }

            PatientSelectionSubView = new PatientSelectionSubView();
            PatientSelectionSubView.SetupVisualElements(patientRoot);
        }

        // ═════════════════════════════════════════════════════════════════
        //  Nextcloud Import tab
        // ═════════════════════════════════════════════════════════════════

        public NextcloudImportSubView NextcloudImportSubView { get; private set; }

        private void SetupNextcloudImportTab()
        {
            VisualElement importRoot =
                RootElement.Q<VisualElement>("MainMenuAdminSubViewNextcloudImportSubView");

            if (importRoot == null)
            {
                Debug.LogError("NextcloudImport Root not found");
                return;
            }

            NextcloudImportSubView = new NextcloudImportSubView();
            NextcloudImportSubView.SetupVisualElements(importRoot);
        }

        // ═════════════════════════════════════════════════════════════════
        //  Data Sources tab
        // ═════════════════════════════════════════════════════════════════

        public ReviewDataSourceSelectorSubView ReviewDataSourceSelectorSubView { get; private set; }

        private void SetupDataSourcesTab()
        {
            VisualElement dataSourcesRoot =
                RootElement.Q<VisualElement>("MainMenuAdminSubViewReviewDataSourceSelectorSubView");

            if (dataSourcesRoot == null)
            {
                Debug.LogError("DataSources Root not found");
                return;
            }

            ReviewDataSourceSelectorSubView = new ReviewDataSourceSelectorSubView();
            ReviewDataSourceSelectorSubView.SetupVisualElements(dataSourcesRoot);
        }

        private void FilterTabsBasedOnDevice()
        {
            bool isTablet = (platformService != null && platformService.ThemeClass == "platform-tablet");

            if (isTablet)
            {
                TabView tabView = RootElement.Q<TabView>();
                if (tabView != null)
                {
                    Tab exportTab = tabView.Q<Tab>("export");
                    Tab failureTab = tabView.Q<Tab>("failure");
                    Tab patientTab = tabView.Q<Tab>("patient");
                    
                    if (exportTab != null) 
                        tabView.Remove(exportTab);
                    if (failureTab != null)
                        tabView.Remove(failureTab);
                    if (patientTab != null)
                        tabView.Remove(patientTab);
                    
                }
            }
        }
    }
}
