using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.Features.Export.Data;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Admin.Scripts
{
    /// <summary>
    /// Download provider for Nextcloud public shares using WebDAV
    /// </summary>
    public class NextcloudPublicShareDownloadProvider : IDownloadProvider
    {
        private TextField urlField;
        private Label validationLabel;
        private Label helperLabel;
        private bool isReady;
        private readonly string initialUrl;
        private readonly Action<string> onUrlChanged;
        
        // Localized strings
        private LocalizedString displayNameLocalized;
        private LocalizedString validationEmptyUrlLocalized;
        private LocalizedString validationInvalidFormatLocalized;
        private LocalizedString validationInvalidSchemeLocalized;
        private LocalizedString validationValidUrlLocalized;
        private LocalizedString errorProviderNotReadyLocalized;
        private LocalizedString downloadSuccessLocalized;
        private LocalizedString downloadFailedLocalized;
        private LocalizedString downloadErrorLocalized;
        
        public string DisplayName => GetLocalizedString(displayNameLocalized);

        // @todo Create UI, see "Resources/UI/Providers/UXML/NextcloudPublicShareUpload.uxml" for reference
        private static string uxmlPath => "UI/Providers/UXML/NextcloudPublicShareDownload";
        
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
        
        public NextcloudPublicShareDownloadProvider(string initialUrl = "", Action<string> onUrlChanged = null)
        {
            this.initialUrl = initialUrl ?? "";
            this.onUrlChanged = onUrlChanged;
            InitializeLocalization();
        }
        
        private void InitializeLocalization()
        {
            displayNameLocalized = new LocalizedString { TableReference = "UIToolkitStringTableCollection", TableEntryReference = "DownloadProviderNextcloudDisplayName" };
            validationEmptyUrlLocalized = new LocalizedString { TableReference = "UIToolkitStringTableCollection", TableEntryReference = "DownloadProviderNextcloudValidationEmptyUrl" };
            validationInvalidFormatLocalized = new LocalizedString { TableReference = "UIToolkitStringTableCollection", TableEntryReference = "DownloadProviderNextcloudValidationInvalidFormat" };
            validationInvalidSchemeLocalized = new LocalizedString { TableReference = "UIToolkitStringTableCollection", TableEntryReference = "DownloadProviderNextcloudValidationInvalidScheme" };
            validationValidUrlLocalized = new LocalizedString { TableReference = "UIToolkitStringTableCollection", TableEntryReference = "DownloadProviderNextcloudValidationValidUrl" };
            errorProviderNotReadyLocalized = new LocalizedString { TableReference = "UIToolkitStringTableCollection", TableEntryReference = "DownloadProviderNextcloudErrorProviderNotReady" };
            downloadSuccessLocalized = new LocalizedString { TableReference = "UIToolkitStringTableCollection", TableEntryReference = "DownloadProviderNextcloudDownloadSuccess" };
            downloadFailedLocalized = new LocalizedString { TableReference = "UIToolkitStringTableCollection", TableEntryReference = "DownloadProviderNextcloudDownloadFailed" };
            downloadErrorLocalized = new LocalizedString { TableReference = "UIToolkitStringTableCollection", TableEntryReference = "DownloadProviderNextcloudDownloadError" };
        }
        
        public void Initialize(VisualElement container)
        {
            VisualTreeAsset visualTree = Resources.Load<VisualTreeAsset>(uxmlPath);
            if (visualTree == null)
            {
                Debug.LogError($"Failed to load UXML at path: {uxmlPath}");
                return;
            }
            
            visualTree.CloneTree(container);
            
            urlField = container.Q<TextField>("nextcloud-url");
            validationLabel = container.Q<Label>("validation-message");
            helperLabel = container.Q<Label>("helper-text");
            
            if (validationLabel != null) validationLabel.style.display = DisplayStyle.None;
            
            urlField.RegisterValueChangedCallback(OnUrlChanged);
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
            if (string.IsNullOrWhiteSpace(url))
            {
                ShowValidationMessage(GetLocalizedString(validationEmptyUrlLocalized), true);
                IsReady = false;
                return;
            }
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uriResult))
            {
                ShowValidationMessage(GetLocalizedString(validationInvalidFormatLocalized), true);
                IsReady = false;
                return;
            }
            if (uriResult.Scheme != Uri.UriSchemeHttp && uriResult.Scheme != Uri.UriSchemeHttps)
            {
                ShowValidationMessage(GetLocalizedString(validationInvalidSchemeLocalized), true);
                IsReady = false;
                return;
            }
            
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

        public async Task<FileListResult> GetAvailableFilesAsync()
        {
            if (!IsReady)
                return FileListResult.Failed(GetLocalizedString(errorProviderNotReadyLocalized));

            string shareUrl = urlField.value.Trim();
            string shareToken = ExtractShareToken(shareUrl);
            
            if (string.IsNullOrEmpty(shareToken))
                return FileListResult.Failed("Could not extract share token from URL.");

            try
            {
                using (HttpClient httpClient = CreateAuthenticatedClient(shareToken))
                {
                    string baseUrl = GetBaseUrl(shareUrl);
                    string targetFolderUrl = $"{baseUrl}/public.php/dav/files/{shareToken}/";

                    // PROPFIND request for WebDAV
                    HttpRequestMessage request = new HttpRequestMessage(new HttpMethod("PROPFIND"), targetFolderUrl);
                    request.Headers.Add("Depth", "1"); // Only get immediate children

                    // Ask specifically for content length and resource type
                    string propfindXml = @"<?xml version=""1.0""?><d:propfind xmlns:d=""DAV:""><d:prop><d:resourcetype/><d:getcontentlength/></d:prop></d:propfind>";
                    request.Content = new StringContent(propfindXml, Encoding.UTF8, "application/xml");

                    HttpResponseMessage response = await httpClient.SendAsync(request);

                    if (!response.IsSuccessStatusCode)
                    {
                        string errorMsg = await response.Content.ReadAsStringAsync();
                        return FileListResult.Failed($"Failed to list files ({response.StatusCode}): {errorMsg}");
                    }

                    string xmlResponse = await response.Content.ReadAsStringAsync();
                    List<RemoteFileInfo> files = ParseWebDavXml(xmlResponse, baseUrl);

                    return FileListResult.Successful(files);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Nextcloud WebDAV PROPFIND error: {ex}");
                return FileListResult.Failed($"Error retrieving file list: {ex.Message}");
            }
        }

        public async Task<DownloadResult> DownloadAsync(RemoteFileInfo fileInfo, string destinationPath, IProgress<float> progress)
        {
            if (!IsReady)
                return DownloadResult.Failed(GetLocalizedString(errorProviderNotReadyLocalized));

            if (fileInfo == null || string.IsNullOrEmpty(fileInfo.DownloadUrl))
                return DownloadResult.Failed("Invalid file information provided.");

            string shareToken = ExtractShareToken(urlField.value.Trim());

            try
            {
                using (HttpClient httpClient = CreateAuthenticatedClient(shareToken))
                {
                    using (HttpResponseMessage response = await httpClient.GetAsync(fileInfo.DownloadUrl, HttpCompletionOption.ResponseHeadersRead))
                    {
                        if (!response.IsSuccessStatusCode)
                        {
                            string errorMsg = await response.Content.ReadAsStringAsync();
                            return DownloadResult.Failed($"{GetLocalizedString(downloadFailedLocalized)} ({response.StatusCode}): {errorMsg}");
                        }

                        long? totalBytes = response.Content.Headers.ContentLength;

                        using (Stream contentStream = await response.Content.ReadAsStreamAsync())
                        using (FileStream fileStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None, 8192, true))
                        {
                            byte[] buffer = new byte[8192];
                            bool isMoreToRead = true;
                            long totalRead = 0;

                            do
                            {
                                int read = await contentStream.ReadAsync(buffer, 0, buffer.Length);
                                if (read == 0)
                                {
                                    isMoreToRead = false;
                                }
                                else
                                {
                                    await fileStream.WriteAsync(buffer, 0, read);
                                    totalRead += read;

                                    if (totalBytes.HasValue && progress != null)
                                    {
                                        progress.Report((float)totalRead / totalBytes.Value);
                                    }
                                }
                            }
                            while (isMoreToRead);
                        }

                        return DownloadResult.Successful(destinationPath, GetLocalizedString(downloadSuccessLocalized));
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Nextcloud download error: {ex}");
                return DownloadResult.Failed($"{GetLocalizedString(downloadErrorLocalized)}: {ex.Message}");
            }
        }

        private HttpClient CreateAuthenticatedClient(string shareToken)
        {
            HttpClient client = new HttpClient();
            client.Timeout = TimeSpan.FromMinutes(30); // Long timeout for now as the zips can grow quite large, change if needed
            
            // WebDAV basic auth on public shares uses the share token as username
            string authValue = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{shareToken}:"));
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", authValue);
            client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
            
            return client;
        }

        private List<RemoteFileInfo> ParseWebDavXml(string xml, string baseUrl)
        {
            List<RemoteFileInfo> result = new List<RemoteFileInfo>();
            
            try
            {
                XDocument doc = XDocument.Parse(xml);
                XNamespace d = "DAV:";
                
                foreach (XElement response in doc.Descendants(d + "response"))
                {
                    string href = response.Element(d + "href")?.Value;
                    
                    if (string.IsNullOrEmpty(href)) continue;
                    
                    string decodedHref = Uri.UnescapeDataString(href);
                    
                    bool isDirectory = response.Descendants(d + "collection").Any();
                    
                    string fileName = Path.GetFileName(decodedHref.TrimEnd('/'));
                    if (string.IsNullOrEmpty(fileName)) continue;

                    long size = 0;
                    XElement contentLength = response.Descendants(d + "getcontentlength").FirstOrDefault();
                    if (contentLength != null && long.TryParse(contentLength.Value, out long parsedSize))
                    {
                        size = parsedSize;
                    }

                    result.Add(new RemoteFileInfo
                    {
                        FileName = fileName,
                        DownloadUrl = $"{baseUrl}{href}",
                        SizeBytes = size,
                        IsDirectory = isDirectory
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to parse WebDAV XML: {ex.Message}");
            }

            return result;
        }
        
        private string ExtractShareToken(string shareUrl)
        {
            try
            {
                Uri uri = new Uri(shareUrl);
                string path = uri.AbsolutePath.TrimEnd('/');
                int sIndex = path.LastIndexOf("/s/", StringComparison.Ordinal);
                if (sIndex >= 0) return path.Substring(sIndex + 3);
                
                int lastSlash = path.LastIndexOf('/');
                if (lastSlash >= 0) return path.Substring(lastSlash + 1);
                
                return null;
            }
            catch
            {
                return null;
            }
        }

        private string GetBaseUrl(string shareUrl)
        {
            Uri uri = new Uri(shareUrl);
            string baseUrl = $"{uri.Scheme}://{uri.Host}";
            if (!uri.IsDefaultPort) baseUrl += $":{uri.Port}";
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
}
