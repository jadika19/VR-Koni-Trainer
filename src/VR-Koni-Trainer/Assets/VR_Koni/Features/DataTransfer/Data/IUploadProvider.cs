using System.Threading.Tasks;
using System.Threading;
using UnityEngine.UIElements;

namespace VR_Koni.Features.DataTransfer.Data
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
        event System.Action<bool> OnReadyStateChanged;
        
        /// <summary>
        /// Initialize the provider with the UI container
        /// </summary>
        /// <param name="container">Container to add provider-specific UI elements to</param>
        void Initialize(VisualElement container);
        
        /// <summary>
        /// Upload the zipped file to the provider's destination
        /// </summary>
        /// <param name="zipFilePath">Path to the zip file to upload</param>
        /// <param name="progress">Progress callback (0.0 to 1.0)</param>
        /// <param name="ct">Cancellation token for aborting an in-progress upload</param>
        /// <returns>Result of the transfer operation</returns>
        Task<TransferResult> UploadAsync(string zipFilePath, System.IProgress<float> progress, CancellationToken ct = default);
        
        /// <summary>
        /// Clean up resources when provider is deselected
        /// </summary>
        void Cleanup();
    }
    
    /// <summary>
    /// Stable result code for transfer operations.
    /// </summary>
    public enum TransferResultCode
    {
        Success,
        Failed,
        Error,
        ProviderNotReady,
        FileNotFound
    }

    /// <summary>
    /// Result of a transfer operation.
    /// </summary>
    public class TransferResult
    {
        public bool Success { get; private set; }
        public TransferResultCode Code { get; private set; }
        public string DetailMessage { get; private set; }
        public string TransferUrl { get; private set; }

        public static TransferResult Successful(string transferUrl = null) =>
            new()
            {
                Success = true,
                Code = TransferResultCode.Success,
                TransferUrl = transferUrl
            };

        public static TransferResult Failed(TransferResultCode code, string detailMessage = null) =>
            new()
            {
                Success = false,
                Code = code,
                DetailMessage = detailMessage
            };
    }
}
