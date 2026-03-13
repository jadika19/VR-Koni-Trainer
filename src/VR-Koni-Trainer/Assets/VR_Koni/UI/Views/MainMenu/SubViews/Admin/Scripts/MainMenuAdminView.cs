using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.Features.Export.Data;
using VR_Koni.GUI;
using VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.PatientSelection.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts;
using VR_Koni.Domain;
using VR_Koni.Features.Export;
using VR_Koni.UserData;
using VR_Koni.UserData.Export;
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
    /// 
    /// This class only manages:
    ///   - Upload provider selection (dropdown, fields, ready state)
    ///   - Export/Upload button wiring (delegates to ExportPresenter)
    ///   - Patient tab setup
    /// 
    /// Refactored from 704 lines → ~170 lines.
    /// </summary>
    public class MainMenuAdminView : IMainMenuView
    {
        public LocalizedString ViewName => L( "MainMenuSettingsViewName", ProjectConstants.UiToolKitLocalizationTableName);
        public VisualElement RootElement { get; private set; }

        // ─── Export / Upload ────────────────────────────────────────────
        
        private Button uploadButton;
        private ExportPresenter exportPresenter;
        private VisualElement dialogLayer;

        // ─── Upload provider selection ──────────────────────────────────

        private DropdownField providerDropdown;
        private VisualElement providerFieldsContainer;
        private Label statusLabel;

        private readonly Dictionary<string, IUploadProvider> availableProviders = new();

        // ═════════════════════════════════════════════════════════════════
        //  IUIView
        // ═════════════════════════════════════════════════════════════════

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            // ── Dialog layer (UIDocument root for overlay dialogs) ───────
            UIDocument uiDoc = Object.FindFirstObjectByType<UIDocument>();
            dialogLayer = uiDoc.rootVisualElement;

            // ── Export upload ──────────────────────────────────
            exportPresenter = ExportFactory.Create();
            exportPresenter.Setup(rootElement, dialogLayer);
            // ── Upload provider UI ──────────────────────────────────────
            providerDropdown = rootElement.Q<DropdownField>("ProviderDropdown");
            providerFieldsContainer = rootElement.Q<VisualElement>("ProviderFieldsContainer");
            statusLabel = rootElement.Q<Label>("StatusLabel");
            
            RegisterProviders();

            if (providerDropdown != null)
            {
                providerDropdown.choices = new List<string>(availableProviders.Keys);
                providerDropdown.RegisterValueChangedCallback(OnProviderChanged);
            }
            
            

            // ── Patient Selection ───────────────────────────────────────
            SetupPatientTab();
        }

        public void SubscribeToEvents()
        {
        }

        public void UnsubscribeFromEvents()
        {
        }

        public void ResetViewSelections()
        {
            if (providerDropdown != null)
                providerDropdown.value = null;

            providerFieldsContainer?.Clear();
            
            if (statusLabel != null)
                statusLabel.text = "";
        }

        // ═════════════════════════════════════════════════════════════════
        //  Provider management
        // ═════════════════════════════════════════════════════════════════

        private void RegisterProviders()
        {
            availableProviders.Clear();

            // Load persisted URL from current user's preferences
            string savedUrl = exportPresenter?.GetSavedNextcloudUrl();

            NextcloudPublicShareProvider nextcloudProvider = new(
                                                                 initialUrl: savedUrl,
                                                                 onUrlChanged: url => SaveNextcloudUrl(url));

            availableProviders.Add(nextcloudProvider.DisplayName, nextcloudProvider);
        }

        private void SaveNextcloudUrl(string url)
        {
            if (DataManager.Instance.CurrentUser?.Preferences == null) return;
            DataManager.Instance.CurrentUser.Preferences.NextcloudUrl = url;
            _ = DataManager.Instance.WriteCurrentUserPreferences();
        }
        private void OnProviderChanged(ChangeEvent<string> evt)
        {
            providerFieldsContainer?.Clear();
            if (statusLabel != null)
                statusLabel.text = "";

            if (string.IsNullOrEmpty(evt.newValue))
                return;

            if (availableProviders.TryGetValue(evt.newValue, out IUploadProvider provider))
            {
                provider?.Initialize(providerFieldsContainer);
                exportPresenter?.OnProviderChanged(provider);
            }
        }

        // ═════════════════════════════════════════════════════════════════
        //  Patient tab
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
    }
}
