using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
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

}
