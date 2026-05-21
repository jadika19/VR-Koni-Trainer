using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.Core.Repositories;
using VR_Koni.Domain;
using VR_Koni.Features.DataTransfer.Data.Upload;
using VR_Koni.Features.DataTransfer.Shared;

namespace VR_Koni.Features.DataTransfer.Providers.Nextcloud
{
    /// <summary>
    /// Upload provider for Nextcloud public shares
    /// </summary>
    public class NextcloudPublicShareProvider : IUploadProvider
    {
        private bool isReady;
        private ParsedNextcloudUrl parsedUrl = ParsedNextcloudUrl.Invalid(
            NextcloudPublicShareUrlValidationStatus.Empty);
        
        public bool IsReady
        {
            get => isReady;
            private set
            {
                if (isReady == value) return;
                isReady = value;
                OnReadyStateChanged?.Invoke(isReady);
            }
        }

        public event Action<bool> OnReadyStateChanged;
        
        public void Configure(ParsedNextcloudUrl parsedUrl)
        {
            this.parsedUrl = parsedUrl;
            IsReady = parsedUrl.IsValid;
        }
        
        public async Task<TransferResult> UploadAsync(string zipFilePath, IProgress<float> progress, CancellationToken ct = default)
        {
            if (!IsReady)
                return TransferResult.Failed(TransferResultCode.ProviderNotReady);

            if (!File.Exists(zipFilePath))
                return TransferResult.Failed(TransferResultCode.FileNotFound, zipFilePath);

            ct.ThrowIfCancellationRequested();
            ParsedNextcloudUrl url = parsedUrl;
            
            try
            {
                if (!url.IsValid)
                    return TransferResult.Failed(
                        TransferResultCode.Failed,
                        "Could not extract share token from URL");

                using HttpClient httpClient = new();
                httpClient.Timeout = TimeSpan.FromMinutes(10); // Long timeout for large files
                httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("VR-Koni-Trainer/1.0");
                    
                // Set up Basic Authentication (username: share token, password: empty)
                string authValue = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{url.ShareToken}:"));
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", authValue);
                    
                // Add required header
                httpClient.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
                    
                string fileName = Path.GetFileName(zipFilePath);
                string uploadUrl = $"{url.WebDavBaseUrl}/public.php/dav/files/{url.ShareToken}/{Uri.EscapeDataString(fileName)}";
                    
                Debug.Log($"Uploading to: {uploadUrl}");
                    
                // Read file
                byte[] fileData = await File.ReadAllBytesAsync(zipFilePath, ct);
                    
                // Create content with progress tracking
                using ProgressableStreamContent content = new(fileData, progress);
                content.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
                        
                // Upload using PUT request
                HttpResponseMessage response = await httpClient.PutAsync(uploadUrl, content, ct);
                        
                progress?.Report(1.0f);
                        
                if (response.IsSuccessStatusCode || response.StatusCode == System.Net.HttpStatusCode.Created)
                {
                    return TransferResult.Successful(url.ShareUrl);
                }

                string errorMessage = await response.Content.ReadAsStringAsync();
                Debug.LogWarning(
                    $"Upload failed with status {(int)response.StatusCode} {response.ReasonPhrase}. Response body length: {errorMessage.Length}");
                return TransferResult.Failed(
                    TransferResultCode.Failed,
                    $"{(int)response.StatusCode} {response.ReasonPhrase}");
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Nextcloud upload error: {ex}");
                return TransferResult.Failed(TransferResultCode.Error, ex.Message);
            }
        }
        
    }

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

        private static string uxmlPath => "UI/Providers/UXML/NextcloudPublicShare";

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

        public void Bind(VisualElement container)
        {
            VisualTreeAsset visualTree = Resources.Load<VisualTreeAsset>(uxmlPath);
            if (!visualTree)
            {
                Debug.LogError($"Failed to load UXML at path: {uxmlPath}. Make sure the file exists in Resources/{uxmlPath}.uxml");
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
    
    /// <summary>
    /// HttpContent wrapper that reports upload progress
    /// </summary>
    internal class ProgressableStreamContent : HttpContent
    {
        private readonly byte[] content;
        private readonly IProgress<float> progress;
        private const float PROGRESS_REPORT_STEP = 0.05f;
        private const int BUFFER_SIZE = 8192;
        
        public ProgressableStreamContent(byte[] content, IProgress<float> progress)
        {
            this.content = content ?? throw new ArgumentNullException(nameof(content));
            this.progress = progress;
        }
        
        protected override async Task SerializeToStreamAsync(Stream stream, System.Net.TransportContext context)
        {
            using MemoryStream memoryStream = new(content);
            byte[] buffer = new byte[BUFFER_SIZE];
            long totalBytes = content.Length;
            long bytesUploaded = 0;
            float lastReportedProgress = 0f;
            int bytesRead;
                
            while ((bytesRead = await memoryStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
            {
                await stream.WriteAsync(buffer, 0, bytesRead);
                bytesUploaded += bytesRead;

                float currentProgress = (float)bytesUploaded / totalBytes;
                if (currentProgress - lastReportedProgress < PROGRESS_REPORT_STEP && currentProgress < 1f)
                    continue;

                lastReportedProgress = currentProgress;
                progress?.Report(currentProgress);
            }
        }
        
        protected override bool TryComputeLength(out long length)
        {
            length = content.Length;
            return true;
        }
    }

    public enum NextcloudPublicShareUrlValidationStatus
    {
        Empty,
        InvalidFormat,
        InvalidScheme,
        Valid
    }

    public readonly struct ParsedNextcloudUrl
    {
        public bool IsValid { get; }
        public NextcloudPublicShareUrlValidationStatus ValidationStatus { get; }
        public string ShareUrl { get; }
        public string ShareToken { get; }
        public string WebDavBaseUrl { get; }

        private ParsedNextcloudUrl(
            bool isValid,
            NextcloudPublicShareUrlValidationStatus validationStatus,
            string shareUrl,
            string shareToken,
            string webDavBaseUrl)
        {
            IsValid = isValid;
            ValidationStatus = validationStatus;
            ShareUrl = shareUrl;
            ShareToken = shareToken;
            WebDavBaseUrl = webDavBaseUrl;
        }

        public static ParsedNextcloudUrl Valid(string shareUrl, string shareToken, string webDavBaseUrl) =>
            new(true, NextcloudPublicShareUrlValidationStatus.Valid, shareUrl, shareToken, webDavBaseUrl);

        public static ParsedNextcloudUrl Invalid(NextcloudPublicShareUrlValidationStatus validationStatus) =>
            new(false, validationStatus, null, null, null);
    }

    public static class NextcloudPublicShareUrlParser
    {
        public static ParsedNextcloudUrl Parse(string shareUrl)
        {
            if (string.IsNullOrWhiteSpace(shareUrl))
                return ParsedNextcloudUrl.Invalid(NextcloudPublicShareUrlValidationStatus.Empty);

            string trimmedUrl = shareUrl.Trim();
            if (!Uri.TryCreate(trimmedUrl, UriKind.Absolute, out Uri uri))
                return ParsedNextcloudUrl.Invalid(NextcloudPublicShareUrlValidationStatus.InvalidFormat);

            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                return ParsedNextcloudUrl.Invalid(NextcloudPublicShareUrlValidationStatus.InvalidScheme);

            string shareToken = ExtractShareToken(uri);
            if (string.IsNullOrWhiteSpace(shareToken))
                return ParsedNextcloudUrl.Invalid(NextcloudPublicShareUrlValidationStatus.InvalidFormat);

            return ParsedNextcloudUrl.Valid(trimmedUrl, shareToken, GetBaseUrl(uri));
        }

        private static string ExtractShareToken(Uri uri)
        {
            string path = uri.AbsolutePath.TrimEnd('/');

            int sIndex = path.LastIndexOf("/s/", StringComparison.Ordinal);
            if (sIndex >= 0)
                return path[(sIndex + 3)..];

            int lastSlash = path.LastIndexOf('/');
            return lastSlash >= 0 ? path[(lastSlash + 1)..] : null;
        }

        private static string GetBaseUrl(Uri uri)
        {
            string baseUrl = $"{uri.Scheme}://{uri.Host}";
            if (!uri.IsDefaultPort)
                baseUrl += $":{uri.Port}";

            return baseUrl;
        }
    }
}
