using System;
using System.Threading;
using System.Threading.Tasks;
using VR_Koni.Features.DataTransfer.Shared;

namespace VR_Koni.Features.DataTransfer.Data.Upload
{
    /// <summary>
    /// Interface for upload providers implementing the Strategy Pattern
    /// </summary>
    public interface IUploadProvider
    {
        /// <summary>
        /// Indicates whether the provider is ready to upload
        /// </summary>
        bool IsReady { get; }

        /// <summary>
        /// Event fired when the ready state changes
        /// </summary>
        event Action<bool> OnReadyStateChanged;

        /// <summary>
        /// Upload the zipped file to the provider's destination
        /// </summary>
        /// <param name="zipFilePath">Path to the zip file to upload</param>
        /// <param name="progress">Progress callback (0.0 to 1.0)</param>
        /// <param name="ct">Cancellation token for aborting an in-progress upload</param>
        /// <returns>Result of the transfer operation</returns>
        Task<TransferResult> UploadAsync(
            string zipFilePath,
            IProgress<float> progress,
            CancellationToken ct = default);
    }
}
