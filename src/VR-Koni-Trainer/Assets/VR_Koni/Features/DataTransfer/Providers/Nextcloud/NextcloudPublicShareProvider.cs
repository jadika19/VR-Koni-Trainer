using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using VR_Koni.Features.DataTransfer.Data.Upload;
using VR_Koni.Features.DataTransfer.Shared;

namespace VR_Koni.Features.DataTransfer.Providers.Nextcloud
{
    /// <summary>
    /// Upload provider adapter for Nextcloud public shares.
    /// It keeps provider readiness state and maps the reusable WebDAV client result to the upload contract.
    /// </summary>
    public class NextcloudPublicShareProvider : IUploadProvider
    {
        private readonly NextcloudPublicShareClient client;
        private bool isReady;
        private ParsedNextcloudUrl parsedUrl = ParsedNextcloudUrl.Invalid(
            NextcloudPublicShareUrlValidationStatus.Empty);

        public NextcloudPublicShareProvider()
            : this(new NextcloudPublicShareClient())
        {
        }

        public NextcloudPublicShareProvider(NextcloudPublicShareClient client)
        {
            this.client = client ?? throw new ArgumentNullException(nameof(client));
        }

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

        /// <summary>
        /// Applies the currently entered public-share URL and updates provider readiness.
        /// Invalid parsed URLs make the provider unavailable for upload.
        /// </summary>
        public void Configure(ParsedNextcloudUrl parsedUrl)
        {
            this.parsedUrl = parsedUrl;
            IsReady = parsedUrl.IsValid;
        }

        /// <summary>
        /// Uploads an already-created zip file to the configured Nextcloud public share.
        /// Performs provider/file preflight checks before delegating WebDAV transfer to <see cref="NextcloudPublicShareClient"/>.
        /// </summary>
        public async Task<TransferResult> UploadAsync(
            string zipFilePath,
            IProgress<float> progress,
            CancellationToken ct = default)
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
                {
                    return TransferResult.Failed(
                                                 TransferResultCode.Failed,
                                                 "Could not extract share token from URL");
                }

                string fileName = Path.GetFileName(zipFilePath);
                NextcloudPublicShareUploadResult uploadResult =
                    await NextcloudPublicShareClient.UploadAsync(url, zipFilePath, fileName, progress, ct);

                if (uploadResult.Success)
                    return TransferResult.Successful(url.ShareUrl);

                Debug.LogWarning(
                                 $"Upload failed with status {uploadResult.StatusCode} {uploadResult.ReasonPhrase}. Response body length: {uploadResult.ResponseBodyLength}");
                return TransferResult.Failed(TransferResultCode.Failed, uploadResult.DetailMessage);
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
}
