using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.Core;

namespace VR_Koni.Features.DataTransfer.Data
{
    /// <summary>
    /// Upload provider for Nextcloud public shares
    /// </summary>
    public class NextcloudPublicShareProvider : IUploadProvider
    {
        private TextField urlField;
        private Label validationLabel;
        private Label helperLabel;
        private bool isReady;
        private ParsedNextcloudUrl parsedUrl = ParsedNextcloudUrl.Invalid(
            NextcloudPublicShareUrlValidationStatus.Empty);
        private readonly string initialUrl;
        private readonly Action<string> onUrlChanged;
        
        // Localized strings - only for DisplayName and dynamic validation/error messages
        private LocalizedString displayNameLocalized;
        private LocalizedString validationEmptyUrlLocalized;
        private LocalizedString validationInvalidFormatLocalized;
        private LocalizedString validationInvalidSchemeLocalized;
        private LocalizedString validationValidUrlLocalized;
        
        public string DisplayName => GetLocalizedString(displayNameLocalized);

        private static string uxmlPath => "UI/Providers/UXML/NextcloudPublicShare";
        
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
        
        public NextcloudPublicShareProvider(string initialUrl = "", Action<string> onUrlChanged = null)
        {
            this.initialUrl = initialUrl ?? "";
            this.onUrlChanged = onUrlChanged;
            InitializeLocalization();
        }
        
        private void InitializeLocalization()
        {
            displayNameLocalized = new LocalizedString
            {
                TableReference = ProjectConstants.StringTableExport,
                TableEntryReference = "NextcloudDisplayName"
            };
            
            validationEmptyUrlLocalized = new LocalizedString
            {
                TableReference = ProjectConstants.StringTableExport,
                TableEntryReference = "NextcloudValidationEmptyUrl"
            };
            
            validationInvalidFormatLocalized = new LocalizedString
            {
                TableReference = ProjectConstants.StringTableExport,
                TableEntryReference = "NextcloudValidationInvalidFormat"
            };
            
            validationInvalidSchemeLocalized = new LocalizedString
            {
                TableReference = ProjectConstants.StringTableExport,
                TableEntryReference = "NextcloudValidationInvalidScheme"
            };
            
            validationValidUrlLocalized = new LocalizedString
            {
                TableReference = ProjectConstants.StringTableExport,
                TableEntryReference = "NextcloudValidationValidUrl"
            };
            
        }
        
        public void Initialize(VisualElement container)
        {
            // Load UXML template
            VisualTreeAsset visualTree = Resources.Load<VisualTreeAsset>(uxmlPath);
            
            if (!visualTree)
            {
                Debug.LogError($"Failed to load UXML at path: {uxmlPath}. Make sure the file exists in Resources/{uxmlPath}.uxml");
                return;
            }
            
            visualTree.CloneTree(container);
            
            // Query elements from UXML
            urlField = container.Q<TextField>("nextcloud-url");
            validationLabel = container.Q<Label>("validation-message");
            helperLabel = container.Q<Label>("helper-text");
            
            // Validate that all required elements were found
            if (urlField == null)
            {
                Debug.LogError("Failed to find TextField 'nextcloud-url' in UXML");
                return;
            }
            
            if (validationLabel == null)
                Debug.LogWarning("Failed to find Label 'validation-message' in UXML");

            if (helperLabel == null)
                Debug.LogWarning("Failed to find Label 'helper-text' in UXML");

            // Hide validation message initially
            if (validationLabel != null)
                validationLabel.style.display = DisplayStyle.None;

            // Register validation
            urlField.RegisterValueChangedCallback(OnUrlChanged);
            // Pre-populate with persisted URL
            if (!string.IsNullOrEmpty(initialUrl))
                urlField.value = initialUrl;
            ValidateUrl(urlField.value);
        }
        
        private void OnUrlChanged(ChangeEvent<string> evt)
        {
            ValidateUrl(evt.newValue);
            onUrlChanged?.Invoke(evt.newValue);
        }
        
        private void ValidateUrl(string url)
        {
            parsedUrl = NextcloudPublicShareUrlParser.Parse(url);
            IsReady = parsedUrl.IsValid;

            switch (parsedUrl.ValidationStatus)
            {
                case NextcloudPublicShareUrlValidationStatus.Valid:
                    ShowValidationMessage(GetLocalizedString(validationValidUrlLocalized), false);
                    break;
                case NextcloudPublicShareUrlValidationStatus.InvalidScheme:
                    ShowValidationMessage(GetLocalizedString(validationInvalidSchemeLocalized), true);
                    break;
                case NextcloudPublicShareUrlValidationStatus.InvalidFormat:
                    ShowValidationMessage(GetLocalizedString(validationInvalidFormatLocalized), true);
                    break;
                case NextcloudPublicShareUrlValidationStatus.Empty:
                default:
                    ShowValidationMessage(GetLocalizedString(validationEmptyUrlLocalized), true);
                    break;
            }
        }
        
        private void ShowValidationMessage(string message, bool isError)
        {
            if (validationLabel == null) return;
            validationLabel.text = message;
            validationLabel.style.color = isError ? Color.red : Color.green;
            validationLabel.style.display = DisplayStyle.Flex;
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
        
        public void Cleanup()
        {
            urlField?.UnregisterValueChangedCallback(OnUrlChanged);
        }
        
        private static string GetLocalizedString(LocalizedString localizedString)
        {
            return localizedString.GetLocalizedString() ?? "Missing Translation";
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
