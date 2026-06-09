using System;
using System.Threading;
using System.Threading.Tasks;
using VR_Koni.Features.DataTransfer.Shared;

namespace VR_Koni.Features.DataTransfer.Data.Import
{
    /// <summary>
    /// Interface for download providers implementing the Strategy Pattern.
    /// Mirrors IUploadProvider for the review-package import direction.
    /// </summary>
    public interface IDownloadProvider
    {
        /// <summary>
        /// Indicates whether the provider is ready to list and download packages.
        /// </summary>
        bool IsReady { get; }

        /// <summary>
        /// Event fired when the ready state changes.
        /// </summary>
        event Action<bool> OnReadyStateChanged;

        /// <summary>
        /// Lists the review packages available at the configured remote location.
        /// </summary>
        Task<DownloadListResult> ListPackagesAsync(CancellationToken ct = default);

        /// <summary>
        /// Downloads the given remote package to a local file path.
        /// </summary>
        /// <param name="package">The remote package to download</param>
        /// <param name="localFilePath">Destination path for the downloaded archive</param>
        /// <param name="progress">Progress callback (0.0 to 1.0)</param>
        /// <param name="ct">Cancellation token for aborting an in-progress download</param>
        Task<TransferResult> DownloadAsync(
            RemotePackageInfo package,
            string localFilePath,
            IProgress<float> progress,
            CancellationToken ct = default);
    }
}
