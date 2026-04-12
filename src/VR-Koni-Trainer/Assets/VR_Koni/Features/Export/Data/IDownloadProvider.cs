using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine.UIElements;

namespace VR_Koni.Features.Export.Data
{
    /// <summary>
    /// Interface for download providers implementing the Strategy Pattern
    /// </summary>
    public interface IDownloadProvider
    {
        /// <summary>
        /// Indicates whether the provider is ready to fetch the file list
        /// </summary>
        bool IsReady { get; }

        /// <summary>
        /// e.g. Next cloud URL, other providers might need other fields
        /// </summary>
        string Key { get; }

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
        /// Fetches a list of available files from the provider's destination
        /// </summary>
        /// <returns>Result containing a list of downloadable files or an error message</returns>
        Task<FileListResult> GetAvailableFilesAsync();

        /// <summary>
        /// Downloads a specific file from the provider
        /// </summary>
        /// <param name="fileInfo">The remote file information to download</param>
        /// <param name="destinationPath">Local file path where the file should be saved</param>
        /// <param name="progress">Progress callback (0.0 to 1.0)</param>
        /// <returns>True if download succeeded, false otherwise</returns>
        Task<DownloadResult> DownloadAsync(RemoteFileInfo fileInfo, string destinationPath, System.IProgress<float> progress);
        
        /// <summary>
        /// Clean up resources when provider is deselected
        /// </summary>
        void Cleanup();
    }

    /// <summary>
    /// Represents a remote file available for download
    /// </summary>
    public class RemoteFileInfo
    {
        public string FileName { get; set; }
        public string DownloadUrl { get; set; }
        public long SizeBytes { get; set; }
        public bool IsDirectory { get; set; }
    }

    /// <summary>
    /// Result of a file list fetch operation
    /// </summary>
    public class FileListResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public List<RemoteFileInfo> Files { get; set; }

        public static FileListResult Successful(List<RemoteFileInfo> files, string message = "Files retrieved successfully")
        {
            return new FileListResult { Success = true, Message = message, Files = files ?? new List<RemoteFileInfo>() };
        }

        public static FileListResult Failed(string message)
        {
            return new FileListResult { Success = false, Message = message, Files = new List<RemoteFileInfo>() };
        }
    }

    /// <summary>
    /// Result of a download operation
    /// </summary>
    public class DownloadResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string SavedFilePath { get; set; }
        
        public static DownloadResult Successful(string savedFilePath, string message = "Download completed successfully")
        {
            return new DownloadResult { Success = true, Message = message, SavedFilePath = savedFilePath };
        }
        
        public static DownloadResult Failed(string message)
        {
            return new DownloadResult { Success = false, Message = message };
        }
    }
}
