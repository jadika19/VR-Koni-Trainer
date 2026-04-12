using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.Features.Export.Data;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Admin.Scripts
{
    /// <summary>
    /// Upload provider for Nextcloud public shares
    /// </summary>
    public class NextcloudPublicShareUploadProvider : IUploadProvider
    {
        private TextField urlField;
        private Label validationLabel;
        private Label helperLabel;
        private bool isReady;
        private readonly string initialUrl;
        private readonly Action<string> onUrlChanged;
        
        // Localized strings - only for DisplayName and dynamic validation/error messages
        private LocalizedString displayNameLocalized;
        private LocalizedString validationEmptyUrlLocalized;
        private LocalizedString validationInvalidFormatLocalized;
        private LocalizedString validationInvalidSchemeLocalized;
        private LocalizedString validationValidUrlLocalized;
        private LocalizedString uploadSuccessLocalized;
        private LocalizedString uploadFailedLocalized;
        private LocalizedString uploadErrorLocalized;
        private LocalizedString errorProviderNotReadyLocalized;
        private LocalizedString errorFileNotFoundLocalized;
        
        public string DisplayName => GetLocalizedString(displayNameLocalized);

        private static string uxmlPath => "UI/Providers/UXML/NextcloudPublicShareUpload";
        
        public bool IsReady
        {
            get => isReady;
            private set
            {
                if (isReady != value)
                {
                    isReady = value;
                    OnReadyStateChanged?.Invoke(isReady);
                }
            }
        }

        public string Key => urlField.value;

        public event Action<bool> OnReadyStateChanged;
        
        public NextcloudPublicShareUploadProvider(string initialUrl = "", Action<string> onUrlChanged = null)
        {
            this.initialUrl = initialUrl ?? "";
            this.onUrlChanged = onUrlChanged;
            InitializeLocalization();
        }
        
        private void InitializeLocalization()
        {
            displayNameLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "UploadProviderNextcloudDisplayName"
            };
            
            validationEmptyUrlLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "UploadProviderNextcloudValidationEmptyUrl"
            };
            
            validationInvalidFormatLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "UploadProviderNextcloudValidationInvalidFormat"
            };
            
            validationInvalidSchemeLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "UploadProviderNextcloudValidationInvalidScheme"
            };
            
            validationValidUrlLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "UploadProviderNextcloudValidationValidUrl"
            };
            
            uploadSuccessLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "UploadProviderNextcloudUploadSuccess"
            };
            
            uploadFailedLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "UploadProviderNextcloudUploadFailed"
            };
            
            uploadErrorLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "UploadProviderNextcloudUploadError"
            };
            
            errorProviderNotReadyLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "UploadProviderNextcloudErrorProviderNotReady"
            };
            
            errorFileNotFoundLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "UploadProviderNextcloudErrorFileNotFound"
            };
        }
        
        public void Initialize(VisualElement container)
        {
            // Load UXML template
            VisualTreeAsset visualTree = Resources.Load<VisualTreeAsset>(uxmlPath);
            
            if (visualTree == null)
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
            {
                Debug.LogWarning("Failed to find Label 'validation-message' in UXML");
            }
            
            if (helperLabel == null)
            {
                Debug.LogWarning("Failed to find Label 'helper-text' in UXML");
            }
            
            // Hide validation message initially
            if (validationLabel != null)
            {
                validationLabel.style.display = DisplayStyle.None;
            }
            
            // Register validation
            urlField.RegisterValueChangedCallback(OnUrlChanged);
            // Pre-populate with persisted URL
            if (!string.IsNullOrEmpty(initialUrl))
            {
                urlField.value = initialUrl;
            }
            ValidateUrl(urlField.value);
        }
        
        private void OnUrlChanged(ChangeEvent<string> evt)
        {
            ValidateUrl(evt.newValue);
            onUrlChanged?.Invoke(evt.newValue);
        }
        
        private void ValidateUrl(string url)
        {
            // Check if URL is empty
            if (string.IsNullOrWhiteSpace(url))
            {
                ShowValidationMessage(GetLocalizedString(validationEmptyUrlLocalized), true);
                IsReady = false;
                return;
            }
            
            // Check if it's a valid URL
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uriResult))
            {
                ShowValidationMessage(GetLocalizedString(validationInvalidFormatLocalized), true);
                IsReady = false;
                return;
            }
            
            // Check if it uses HTTP or HTTPS
            if (uriResult.Scheme != Uri.UriSchemeHttp && uriResult.Scheme != Uri.UriSchemeHttps)
            {
                ShowValidationMessage(GetLocalizedString(validationInvalidSchemeLocalized), true);
                IsReady = false;
                return;
            }
            
            // All validations passed
            ShowValidationMessage(GetLocalizedString(validationValidUrlLocalized), false);
            IsReady = true;
        }
        
        private void ShowValidationMessage(string message, bool isError)
        {
            if (validationLabel != null)
            {
                validationLabel.text = message;
                validationLabel.style.color = isError ? Color.red : Color.green;
                validationLabel.style.display = DisplayStyle.Flex;
            }
        }
        
        public async Task<UploadResult> UploadAsync(string zipFilePath, IProgress<float> progress)
        {
            if (!IsReady)
            {
                return UploadResult.Failed(GetLocalizedString(errorProviderNotReadyLocalized));
            }
            
            if (!File.Exists(zipFilePath))
            {
                return UploadResult.Failed(GetLocalizedString(errorFileNotFoundLocalized));
            }
            
            string shareUrl = urlField.value.Trim();
            
            try
            {
                // Extract share token from URL
                // URL format: https://cloud.h-da.de/s/rtfxeoQ35zLRc9y
                string shareToken = ExtractShareToken(shareUrl);
                if (string.IsNullOrEmpty(shareToken))
                {
                    return UploadResult.Failed("Could not extract share token from URL");
                }
                
                using (HttpClient httpClient = new HttpClient())
                {
                    httpClient.Timeout = TimeSpan.FromMinutes(10); // Long timeout for large files
                    
                    // Set up Basic Authentication (username: share token, password: empty)
                    string authValue = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{shareToken}:"));
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", authValue);
                    
                    // Add required header
                    httpClient.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
                    
                    // Construct WebDAV URL
                    // Format: https://cloud.h-da.de/public.php/dav/files/rtfxeoQ35zLRc9y/filename.zip
                    string baseUrl = GetBaseUrl(shareUrl);
                    string fileName = Path.GetFileName(zipFilePath);
                    string uploadUrl = $"{baseUrl}/public.php/dav/files/{shareToken}/{fileName}";
                    
                    Debug.Log($"Uploading to: {uploadUrl}");
                    
                    // Read file
                    byte[] fileData = await File.ReadAllBytesAsync(zipFilePath);
                    
                    // Create content with progress tracking
                    using (ProgressableStreamContent content = new ProgressableStreamContent(fileData, progress))
                    {
                        content.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
                        
                        // Upload using PUT request
                        HttpResponseMessage response = await httpClient.PutAsync(uploadUrl, content);
                        
                        progress?.Report(1.0f);
                        
                        if (response.IsSuccessStatusCode || response.StatusCode == System.Net.HttpStatusCode.Created)
                        {
                            string successMessage = GetLocalizedString(uploadSuccessLocalized);
                            return UploadResult.Successful(successMessage, shareUrl);
                        }
                        else
                        {
                            string errorMessage = await response.Content.ReadAsStringAsync();
                            string failedMessage = GetLocalizedString(uploadFailedLocalized);
                            Debug.LogError($"Upload failed with status {response.StatusCode}: {errorMessage}");
                            return UploadResult.Failed($"{failedMessage} ({response.StatusCode}): {errorMessage}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Nextcloud upload error: {ex}");
                string errorMessage = GetLocalizedString(uploadErrorLocalized);
                return UploadResult.Failed($"{errorMessage}: {ex.Message}");
            }
        }
        
        private string ExtractShareToken(string shareUrl)
        {
            // Extract token from URLs like:
            // https://cloud.h-da.de/s/rtfxeoQ35zLRc9y
            // https://cloud.h-da.de/index.php/s/rtfxeoQ35zLRc9y
            
            try
            {
                Uri uri = new Uri(shareUrl);
                string path = uri.AbsolutePath;
                
                // Remove trailing slash
                path = path.TrimEnd('/');
                
                // Get the last segment after /s/
                int sIndex = path.LastIndexOf("/s/", StringComparison.Ordinal);
                if (sIndex >= 0)
                {
                    return path.Substring(sIndex + 3);
                }
                
                // Fallback: just get the last segment
                int lastSlash = path.LastIndexOf('/');
                if (lastSlash >= 0)
                {
                    return path.Substring(lastSlash + 1);
                }
                
                return null;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error extracting share token: {ex.Message}");
                return null;
            }
        }
        
        private string GetBaseUrl(string shareUrl)
        {
            // Extract base URL from share URL
            // From: https://cloud.h-da.de/s/rtfxeoQ35zLRc9y
            // To: https://cloud.h-da.de
            
            Uri uri = new Uri(shareUrl);
            string baseUrl = $"{uri.Scheme}://{uri.Host}";
            if (!uri.IsDefaultPort)
            {
                baseUrl += $":{uri.Port}";
            }
            
            return baseUrl;
        }
        
        public void Cleanup()
        {
            if (urlField != null)
            {
                urlField.UnregisterValueChangedCallback(OnUrlChanged);
            }
        }
        
        private string GetLocalizedString(LocalizedString localizedString)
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
        private const int BUFFER_SIZE = 8192;
        
        public ProgressableStreamContent(byte[] content, IProgress<float> progress)
        {
            this.content = content ?? throw new ArgumentNullException(nameof(content));
            this.progress = progress;
        }
        
        protected override async Task SerializeToStreamAsync(Stream stream, System.Net.TransportContext context)
        {
            using (MemoryStream memoryStream = new MemoryStream(content))
            {
                byte[] buffer = new byte[BUFFER_SIZE];
                long totalBytes = content.Length;
                long bytesUploaded = 0;
                int bytesRead;
                
                while ((bytesRead = await memoryStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                {
                    await stream.WriteAsync(buffer, 0, bytesRead);
                    bytesUploaded += bytesRead;
                    
                    progress?.Report((float)bytesUploaded / totalBytes);
                }
            }
        }
        
        protected override bool TryComputeLength(out long length)
        {
            length = content.Length;
            return true;
        }
    }
}
