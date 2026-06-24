using System;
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
        private Label validationIcon;

        public event Action<bool> OnUrlValidationStateChanged;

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
            validationIcon = container.Q<Label>("validation-icon");

            if (urlField == null)
            {
                Debug.LogError("Failed to find TextField 'nextcloud-url' in UXML");
                return;
            }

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
            validationIcon = null;
        }

        private void OnUrlChanged(ChangeEvent<string> evt)
        {
            SaveNextcloudUrl(evt.newValue);
            ValidateUrl(evt.newValue);
        }

        private void ValidateUrl(string url)
        {
            ParsedNextcloudUrl parsedUrl = NextcloudPublicShareUrlParser.Parse(url);
            transport.Configure(parsedUrl);
            
            if (validationIcon != null)
            {
                validationIcon.RemoveFromClassList("validation-icon--valid");
                validationIcon.RemoveFromClassList("validation-icon--invalid");
            }

            switch (parsedUrl.ValidationStatus)
            {
                case NextcloudPublicShareUrlValidationStatus.Valid:
                    if (validationIcon != null)
                    {
                        validationIcon.text = "✓";
                        validationIcon.AddToClassList("validation-icon--valid");
                    }
                    OnUrlValidationStateChanged?.Invoke(true);
                    break;
                case NextcloudPublicShareUrlValidationStatus.InvalidScheme:
                case NextcloudPublicShareUrlValidationStatus.InvalidFormat:
                case NextcloudPublicShareUrlValidationStatus.Empty:
                default:
                    if (validationIcon != null)
                    {
                        validationIcon.text = "X";
                        validationIcon.AddToClassList("validation-icon--invalid");
                    }
                    OnUrlValidationStateChanged?.Invoke(false);
                    break;
            }
        }

        private void SaveNextcloudUrl(string url)
        {
            if (user?.Preferences == null || preferencesRepository == null) return;
            user.Preferences.NextcloudUrl = url;
            _ = preferencesRepository.SaveAsync(user.Username, user.Preferences);
        }
    }
}
