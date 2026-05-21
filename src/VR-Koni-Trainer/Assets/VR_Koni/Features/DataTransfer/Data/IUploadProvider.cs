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
        /// <returns>True if upload succeeded, false otherwise</returns>
        Task<UploadResult> UploadAsync(string zipFilePath, System.IProgress<float> progress, CancellationToken ct = default);
        
        /// <summary>
        /// Clean up resources when provider is deselected
        /// </summary>
        void Cleanup();
    }
    
    /// <summary>
    /// Result of an upload operation
    /// </summary>
    public class UploadResult
    {
        public bool Success { get; private set; }
        public string Message { get; private set; }
        public string UploadUrl { get; private set; }
        
        public static UploadResult Successful(string message = "Upload completed successfully", string uploadUrl = null)
        {
            return new UploadResult { Success = true, Message = message, UploadUrl = uploadUrl };
        }
        
        public static UploadResult Failed(string message)
        {
            return new UploadResult { Success = false, Message = message };
        }
    }
}
