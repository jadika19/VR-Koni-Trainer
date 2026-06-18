using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using VR_Koni.Core;
using VR_Koni.Features.DataTransfer.Data.Import;
using VR_Koni.Features.DataTransfer.Shared;

namespace VR_Koni.Features.DataTransfer.Providers.Nextcloud
{
    /// <summary>
    /// Download provider adapter for Nextcloud public shares.
    /// Keeps provider readiness state and maps the reusable WebDAV client results to the import contracts.
    /// </summary>
    public class NextcloudPublicShareDownloadProvider : IDownloadProvider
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

        /// <summary>
        /// Applies the currently entered public-share URL and updates provider readiness.
        /// Invalid parsed URLs make the provider unavailable for download.
        /// </summary>
        public void Configure(ParsedNextcloudUrl parsedUrl)
        {
            this.parsedUrl = parsedUrl;
            IsReady = parsedUrl.IsValid;
        }

        /// <summary>
        /// Lists the zip packages in the configured public share, mapping each to a <see cref="RemotePackageInfo"/>.
        /// </summary>
        public async Task<DownloadListResult> ListPackagesAsync(CancellationToken ct = default)
        {
            if (!IsReady)
                return DownloadListResult.Failed(TransferResultCode.ProviderNotReady);

            ParsedNextcloudUrl url = parsedUrl;

            try
            {
                NextcloudPublicShareListResult listResult = await NextcloudPublicShareClient.ListAsync(url, ct);

                if (!listResult.Success)
                    return DownloadListResult.Failed(TransferResultCode.Failed, listResult.DetailMessage);

                List<RemotePackageInfo> packages = new();
                foreach (NextcloudRemoteFile file in listResult.Files)
                {
                    if (!IsPackageFile(file.Name))
                        continue;

                    // Old-convention packages have no deviceId and can't be matched/deduped against
                    // downloaded sources, so we don't offer them for download.
                    if (!ReviewPackageFileName.TryParse(file.Name, out _, out _))
                        continue;

                    packages.Add(new RemotePackageInfo(file.Name, file.SizeBytes, file.LastModifiedUtc));
                }

                return DownloadListResult.Successful(packages);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Nextcloud list error: {ex}");
                return DownloadListResult.Failed(TransferResultCode.Error, ex.Message);
            }
        }

        /// <summary>
        /// Downloads the selected package from the configured public share to <paramref name="localFilePath"/>.
        /// </summary>
        public async Task<TransferResult> DownloadAsync(
            RemotePackageInfo package,
            string localFilePath,
            IProgress<float> progress,
            CancellationToken ct = default)
        {
            if (!IsReady)
                return TransferResult.Failed(TransferResultCode.ProviderNotReady);

            if (package == null || string.IsNullOrEmpty(package.FileName))
                return TransferResult.Failed(TransferResultCode.FileNotFound);

            ct.ThrowIfCancellationRequested();
            ParsedNextcloudUrl url = parsedUrl;

            try
            {
                NextcloudPublicShareDownloadResult downloadResult =
                    await NextcloudPublicShareClient.DownloadAsync(url, package.FileName, localFilePath, progress, ct);

                if (downloadResult.Success)
                    return TransferResult.Successful(url.ShareUrl);

                Debug.LogWarning(
                    $"Download failed with status {downloadResult.StatusCode} {downloadResult.ReasonPhrase}.");
                return TransferResult.Failed(TransferResultCode.Failed, downloadResult.DetailMessage);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Nextcloud download error: {ex}");
                return TransferResult.Failed(TransferResultCode.Error, ex.Message);
            }
        }

        private static bool IsPackageFile(string fileName) =>
            !string.IsNullOrEmpty(fileName) &&
            fileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
    }
}
