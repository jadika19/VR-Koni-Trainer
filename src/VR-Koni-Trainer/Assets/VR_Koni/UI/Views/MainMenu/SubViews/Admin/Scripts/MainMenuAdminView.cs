using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.Export.Views;
using VR_Koni.GUI;
using VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.PatientSelection.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts;
using static VR_Koni.UI.Common.Scripts.Helper.LocalizationHelper;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Admin.Scripts
{
    /// <summary>
    /// Admin view in the main menu.
    /// Implements IUIView (the project's presenter pattern).
    /// 
    /// Delegates feature logic to:
    ///   - ExportFlowController → export/upload dialog flow
    ///   - PatientSelectionSubView → patient selection (future: PatientLifetimeScope)
    /// 
    /// This class only manages:
    ///   - Upload provider selection (dropdown, fields, ready state)
    ///   - Export/Upload button wiring (delegates to ExportFlowController)
    ///   - Patient tab setup
    /// 
    /// Refactored from 704 lines → ~170 lines.
    /// </summary>
    public class MainMenuAdminView : IMainMenuView
    {
        public LocalizedString ViewName => L( "MainMenuSettingsViewName", ProjectConstants.UiToolKitLocalizationTableName);
        public VisualElement RootElement { get; private set; }

        // ─── Export / Upload ────────────────────────────────────────────

        private Button exportButton;
        private Button uploadButton;
        private ExportFlowController exportFlow;
        private VisualElement dialogLayer;

        // ─── Upload provider selection ──────────────────────────────────

        private DropdownField providerDropdown;
        private VisualElement providerFieldsContainer;
        private Label statusLabel;

        private readonly Dictionary<string, IUploadProvider> availableProviders = new();
        private IUploadProvider currentProvider;

        // ═════════════════════════════════════════════════════════════════
        //  IUIView
        // ═════════════════════════════════════════════════════════════════

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            // ── Dialog layer (UIDocument root for overlay dialogs) ───────
            UIDocument uiDoc = Object.FindFirstObjectByType<UIDocument>();
            dialogLayer = uiDoc.rootVisualElement;

            // ── Export / Upload buttons ─────────────────────────────────
            exportButton = rootElement.Q<Button>("ExportStatisticsButton");
            uploadButton = rootElement.Q<Button>("UploadButton");

            // ── Upload provider UI ──────────────────────────────────────
            providerDropdown = rootElement.Q<DropdownField>("ProviderDropdown");
            providerFieldsContainer = rootElement.Q<VisualElement>("ProviderFieldsContainer");
            statusLabel = rootElement.Q<Label>("StatusLabel");

            if (uploadButton != null)
                uploadButton.SetEnabled(false);

            RegisterProviders();

            if (providerDropdown != null)
            {
                providerDropdown.choices = new List<string>(availableProviders.Keys);
                providerDropdown.RegisterValueChangedCallback(OnProviderChanged);
            }

            // ── Export flow controller ──────────────────────────────────
            exportFlow = ExportFactory.Create();

            // ── Patient Selection ───────────────────────────────────────
            SetupPatientTab();
        }

        public void SubscribeToEvents()
        {
            if (exportButton != null)
                exportButton.clicked += OnExportClicked;

            if (uploadButton != null)
                uploadButton.clicked += OnUploadClicked;
        }

        public void UnsubscribeFromEvents()
        {
            if (exportButton != null)
                exportButton.clicked -= OnExportClicked;

            if (uploadButton != null)
                uploadButton.clicked -= OnUploadClicked;

            exportFlow?.Dispose();

            if (currentProvider != null)
            {
                currentProvider.OnReadyStateChanged -= OnProviderReadyStateChanged;
                currentProvider.Cleanup();
            }
        }

        public void ResetViewSelections()
        {
            if (providerDropdown != null)
                providerDropdown.value = null;

            providerFieldsContainer?.Clear();

            if (uploadButton != null)
                uploadButton.SetEnabled(false);

            if (statusLabel != null)
                statusLabel.text = "";

            if (currentProvider != null)
            {
                currentProvider.OnReadyStateChanged -= OnProviderReadyStateChanged;
                currentProvider.Cleanup();
                currentProvider = null;
            }
        }

        // ═════════════════════════════════════════════════════════════════
        //  Export / Upload — delegates to ExportFlowController
        // ═════════════════════════════════════════════════════════════════

        private void OnExportClicked()
        {
            if (exportFlow.IsRunning) return;
            exportFlow.StartExportFlow(dialogLayer);
        }

        private void OnUploadClicked()
        {
            if (exportFlow.IsRunning) return;

            if (currentProvider == null || !currentProvider.IsReady)
            {
                Debug.LogWarning("No upload provider selected or provider not ready.");
                return;
            }

            exportFlow.StartUploadFlow(currentProvider, dialogLayer);
        }

        // ═════════════════════════════════════════════════════════════════
        //  Provider management
        // ═════════════════════════════════════════════════════════════════

        private void RegisterProviders()
        {
            NextcloudPublicShareProvider nextcloudProvider = new();
            availableProviders.Add(nextcloudProvider.DisplayName, nextcloudProvider);
        }

        private void OnProviderChanged(ChangeEvent<string> evt)
        {
            if (currentProvider != null)
            {
                currentProvider.OnReadyStateChanged -= OnProviderReadyStateChanged;
                currentProvider.Cleanup();
            }

            providerFieldsContainer?.Clear();
            currentProvider = null;

            if (uploadButton != null)
                uploadButton.SetEnabled(false);

            if (statusLabel != null)
                statusLabel.text = "";

            if (string.IsNullOrEmpty(evt.newValue))
                return;

            if (availableProviders.TryGetValue(evt.newValue, out IUploadProvider provider))
            {
                currentProvider = provider;
                currentProvider.OnReadyStateChanged += OnProviderReadyStateChanged;
                currentProvider.Initialize(providerFieldsContainer);

                if (uploadButton != null)
                    uploadButton.SetEnabled(currentProvider.IsReady);
            }
        }

        private void OnProviderReadyStateChanged(bool isReady)
        {
            uploadButton?.SetEnabled(isReady);
            if (statusLabel == null) return;
            statusLabel.text = isReady ? L("ProviderReady", "Export").GetLocalizedString() : "";
        }

        // ═════════════════════════════════════════════════════════════════
        //  Patient tab
        // ═════════════════════════════════════════════════════════════════

        private void SetupPatientTab()
        {
            VisualElement patientRoot =
                RootElement.Q<VisualElement>("MainMenuAdminSubViewPatientSelectionSubView");

            if (patientRoot == null)
            {
                Debug.LogError("PatientSelection Root not found");
                return;
            }

            PatientSelectionSubView patientSubView = new PatientSelectionSubView();
            patientSubView.SetupVisualElements(patientRoot);
        }
    }
}
