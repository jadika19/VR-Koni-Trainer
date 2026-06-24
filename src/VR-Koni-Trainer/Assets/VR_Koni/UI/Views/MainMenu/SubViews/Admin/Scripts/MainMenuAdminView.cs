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
        private readonly ReviewDataSourceSelectorPresenter reviewDataSourceSelectorPresenter;
        private readonly IPlatformService platformService;
        private readonly NextcloudImportPresenter nextcloudImportPresenter;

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
            ReviewDataSourceSelectorPresenter reviewDataSourceSelectorPresenter,
            IPlatformService platformService,
            NextcloudImportPresenter nextcloudImportPresenter)
        {
            this.exportPresenter = exportPresenter;
            this.sessionService = sessionService;
            this.preferencesRepository = preferencesRepository;
            this.adminSettingsRepo = adminSettingsRepo;
            this.patientSelectionPresenter = patientSelectionPresenter;
            this.reviewDataSourceSelectorPresenter = reviewDataSourceSelectorPresenter;
            this.platformService = platformService;
            this.nextcloudImportPresenter = nextcloudImportPresenter;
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
            SetupPatientTab();

            // ── Review Source Selection ─────────────────────────────────
            SetupReviewSourceTab();

            // ── Nextcloud Import ────────────────────────────────────────
            SetupNextcloudImportTab();
        }

        public void SubscribeToEvents()
        {
            providerDropdown?.RegisterValueChangedCallback(OnProviderChanged);

            if (PatientSelectionSubView != null)
                patientSelectionPresenter?.Bind(PatientSelectionSubView);

            if (ReviewDataSourceSelectorSubView != null)
                reviewDataSourceSelectorPresenter?.Bind(ReviewDataSourceSelectorSubView);

            if (NextcloudImportSubView != null)
                nextcloudImportPresenter?.Bind(NextcloudImportSubView);
        }

        public void UnsubscribeFromEvents()
        {
            patientSelectionPresenter?.Unbind();
            reviewDataSourceSelectorPresenter?.Unbind();
            nextcloudImportPresenter?.Unbind();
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
            foreach (var kvp in availableProviders)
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
                foreach (var kvp in availableProviders)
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
        public ReviewDataSourceSelectorSubView ReviewDataSourceSelectorSubView { get; private set; }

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

        private void SetupReviewSourceTab()
        {
            VisualElement reviewRoot =
                RootElement.Q<VisualElement>("MainMenuAdminSubViewReviewSourcesSubView");

            if (reviewRoot == null)
            {
                // Note: This might happen if the template is not properly named in UXML
                // or if it's not present for some reason.
                return;
            }

            if (!platformService.CanSelectReviewSources)
            {
                // Hide the tab content
                reviewRoot.SetIsVisible(false);
                
                // Also hide the tab header if we can find it
                Tab tab = RootElement.Query<Tab>()
                    .Where(t => t.Q("MainMenuAdminSubViewReviewSourcesSubView") != null)
                    .First();
                tab?.SetIsVisible(false);
                
                return;
            }

            ReviewDataSourceSelectorSubView = new ReviewDataSourceSelectorSubView();
            ReviewDataSourceSelectorSubView.SetupVisualElements(reviewRoot);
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
    }
}
