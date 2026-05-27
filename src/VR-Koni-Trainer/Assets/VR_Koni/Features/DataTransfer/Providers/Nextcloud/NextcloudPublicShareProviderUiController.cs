using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.Core.Repositories;
using VR_Koni.Domain;

namespace VR_Koni.Features.DataTransfer.Providers.Nextcloud
{
    /// <summary>
    /// UI Toolkit controller for Nextcloud public-share provider settings.
    /// It binds the provider UXML, validates URL input, toggles pre-localized validation labels,
    /// persists URL changes, and configures the UI-free upload transport.
    /// </summary>
    public class NextcloudPublicShareProviderUiController
    {
        private readonly NextcloudPublicShareProvider transport;
        private readonly IPreferencesRepository preferencesRepository;
        private readonly User user;
        private readonly string initialUrl;
        private TextField urlField;
        private Label validationEmptyUrlLabel;
        private Label validationInvalidFormatLabel;
        private Label validationInvalidSchemeLabel;
        private Label validationValidUrlLabel;

        private const string UXML_PATH = "UI/Providers/UXML/NextcloudPublicShare";

        public NextcloudPublicShareProviderUiController(
            NextcloudPublicShareProvider transport,
            IPreferencesRepository preferencesRepository,
            User user)
        {
            this.transport = transport;
            this.preferencesRepository = preferencesRepository;
            this.user = user;
            initialUrl = user?.Preferences?.NextcloudUrl ?? "";
        }

        /// <summary>
        /// Loads and binds the Nextcloud provider settings UI into the supplied container.
        /// The current saved URL is prefilled and immediately validated so the transport readiness is up to date.
        /// </summary>
        public void Bind(VisualElement container)
        {
            if (container == null)
            {
                Debug.LogError("Cannot bind Nextcloud provider UI without a container.");
                return;
            }

            VisualTreeAsset visualTree = Resources.Load<VisualTreeAsset>(UXML_PATH);
            if (!visualTree)
            {
                Debug.LogError($"Failed to load UXML at path: {UXML_PATH}. Make sure the file exists in Resources/{UXML_PATH}.uxml");
                return;
            }

            visualTree.CloneTree(container);

            urlField = container.Q<TextField>("nextcloud-url");
            validationEmptyUrlLabel = container.Q<Label>("validation-empty-url");
            validationInvalidFormatLabel = container.Q<Label>("validation-invalid-format");
            validationInvalidSchemeLabel = container.Q<Label>("validation-invalid-scheme");
            validationValidUrlLabel = container.Q<Label>("validation-valid-url");

            if (urlField == null)
            {
                Debug.LogError("Failed to find TextField 'nextcloud-url' in UXML");
                return;
            }

            if (validationEmptyUrlLabel == null)
                Debug.LogWarning("Failed to find Label 'validation-empty-url' in UXML");
            if (validationInvalidFormatLabel == null)
                Debug.LogWarning("Failed to find Label 'validation-invalid-format' in UXML");
            if (validationInvalidSchemeLabel == null)
                Debug.LogWarning("Failed to find Label 'validation-invalid-scheme' in UXML");
            if (validationValidUrlLabel == null)
                Debug.LogWarning("Failed to find Label 'validation-valid-url' in UXML");

            urlField.RegisterValueChangedCallback(OnUrlChanged);
            if (!string.IsNullOrEmpty(initialUrl))
                urlField.value = initialUrl;

            ValidateUrl(urlField.value);
        }

        /// <summary>
        /// Detaches UI callbacks and clears element references owned by this controller.
        /// </summary>
        public void Unbind()
        {
            urlField?.UnregisterValueChangedCallback(OnUrlChanged);
            urlField = null;
            validationEmptyUrlLabel = null;
            validationInvalidFormatLabel = null;
            validationInvalidSchemeLabel = null;
            validationValidUrlLabel = null;
        }

        private void OnUrlChanged(ChangeEvent<string> evt)
        {
            ValidateUrl(evt.newValue);
            SaveNextcloudUrl(evt.newValue);
        }

        private void ValidateUrl(string url)
        {
            ParsedNextcloudUrl parsedUrl = NextcloudPublicShareUrlParser.Parse(url);
            transport.Configure(parsedUrl);

            switch (parsedUrl.ValidationStatus)
            {
                case NextcloudPublicShareUrlValidationStatus.Valid:
                    ShowValidationLabel(validationValidUrlLabel);
                    break;
                case NextcloudPublicShareUrlValidationStatus.InvalidScheme:
                    ShowValidationLabel(validationInvalidSchemeLabel);
                    break;
                case NextcloudPublicShareUrlValidationStatus.InvalidFormat:
                    ShowValidationLabel(validationInvalidFormatLabel);
                    break;
                case NextcloudPublicShareUrlValidationStatus.Empty:
                default:
                    ShowValidationLabel(validationEmptyUrlLabel);
                    break;
            }
        }

        private void ShowValidationLabel(Label visibleLabel)
        {
            SetValidationLabelVisible(validationEmptyUrlLabel, visibleLabel);
            SetValidationLabelVisible(validationInvalidFormatLabel, visibleLabel);
            SetValidationLabelVisible(validationInvalidSchemeLabel, visibleLabel);
            SetValidationLabelVisible(validationValidUrlLabel, visibleLabel);
        }

        private static void SetValidationLabelVisible(Label label, Label visibleLabel)
        {
            if (label == null) return;
            label.style.display = label == visibleLabel ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void SaveNextcloudUrl(string url)
        {
            if (user?.Preferences == null || preferencesRepository == null) return;
            user.Preferences.NextcloudUrl = url;
            _ = preferencesRepository.SaveAsync(user.Username, user.Preferences);
        }
    }
}
