using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using CompressionLevel = System.IO.Compression.CompressionLevel;

namespace VR_Koni.Features.DataTransfer.Data.Upload
{
    /// <summary>
    /// Manages the generic file upload process
    /// </summary>
    public class UploadManager
    {
        private readonly string tempDirectory = Path.Combine(Application.temporaryCachePath, "Uploads");
        private readonly List<string> filesToUpload = new();
        private readonly List<string> foldersToUpload = new();

        /// <summary>
        /// Add a file to be included in the upload
        /// </summary>
        public void AddFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                Debug.LogWarning($"File does not exist: {filePath}");
                return;
            }

            if (!filesToUpload.Contains(filePath))
                filesToUpload.Add(filePath);
        }

        /// <summary>
        /// Add a folder (with all subfolders and files) to be included in the upload
        /// </summary>
        /// <param name="folderPath">Path to the folder to include</param>
        public void AddFolder(string folderPath)
        {
            if (!Directory.Exists(folderPath))
            {
                Debug.LogWarning($"Folder does not exist: {folderPath}");
                return;
            }

            if (!foldersToUpload.Contains(folderPath))
                foldersToUpload.Add(folderPath);
        }

        /// <summary>
        /// Clear all files and folders from the upload list
        /// </summary>
        public void ClearFiles()
        {
            filesToUpload.Clear();
            foldersToUpload.Clear();
        }

        /// <summary>
        /// Create a zip file containing all the files and folders to upload
        /// </summary>
        /// <param name="progress">Progress callback (0.0 to 1.0)</param>
        /// <param name="ct">cancel token</param>
        /// <param name="fileName">Desired zip file name (incl. extension). Falls back to a timestamped
        /// name when null/empty.</param>
        /// <returns>Path to the created zip file</returns>
        public async Task<string> CreateZipAsync(
            IProgress<float> progress = null, CancellationToken ct = default, string fileName = null)
        {
            if (filesToUpload.Count == 0 && foldersToUpload.Count == 0)
                throw new InvalidOperationException("No files or folders to upload. Add files or folders first.");

            // Ensure temp directory exists
            if (!Directory.Exists(tempDirectory))
                Directory.CreateDirectory(tempDirectory);

            string fallbackTimestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string zipFileName = string.IsNullOrEmpty(fileName)
                ? $"upload_{fallbackTimestamp}.zip"
                : fileName;
            string zipPath = Path.Combine(tempDirectory, zipFileName);

            // Delete if already exists
            if (File.Exists(zipPath))
                File.Delete(zipPath);

            await Task.Run(() =>
            {
                ct.ThrowIfCancellationRequested();

                using ZipArchive archive = ZipFile.Open(zipPath, ZipArchiveMode.Create);
                // Calculate total items for progress
                int totalItems = filesToUpload.Count;
                foreach (string folder in foldersToUpload)
                {
                    totalItems += GetFileCount(folder);
                }
                int processedItems = 0;

                // Add individual files
                foreach (string filePath in filesToUpload)
                {
                    ct.ThrowIfCancellationRequested();

                    if (!File.Exists(filePath))
                    {
                        Debug.LogWarning($"Skipping missing file: {filePath}");
                        continue;
                    }

                    try
                    {
                        // Use just the filename in the zip (at root level)
                        string entryName = Path.GetFileName(filePath);
                        archive.CreateEntryFromFile(filePath, entryName, CompressionLevel.Optimal);

                        processedItems++;
                        progress?.Report((float)processedItems / totalItems);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"Error adding file {filePath} to zip: {ex.Message}");
                    }
                }

                // Add folders with their structure
                foreach (string folderPath in foldersToUpload)
                {
                    ct.ThrowIfCancellationRequested();

                    if (!Directory.Exists(folderPath))
                    {
                        Debug.LogWarning($"Skipping missing folder: {folderPath}");
                        continue;
                    }

                    try
                    {
                        AddFolderToZip(archive, folderPath, ref processedItems, totalItems, progress, ct);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"Error adding folder {folderPath} to zip: {ex.Message}");
                    }
                }
            }, ct);

            return zipPath;
        }

        /// <summary>
        /// Recursively add a folder and all its contents to the zip archive
        /// </summary>
        private static void AddFolderToZip(ZipArchive archive, string folderPath, ref int processedItems, int totalItems,
                                           IProgress<float> progress, CancellationToken ct)
        {
            // Get the folder name to use as the base entry name
            string folderName =
                Path.GetFileName(folderPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

            // Get all files in the folder (recursively)
            string[] files = Directory.GetFiles(folderPath, "*", SearchOption.AllDirectories);

            foreach (string filePath in files)
            {
                ct.ThrowIfCancellationRequested();

                try
                {
                    // Calculate relative path from the folder being added
                    string relativePath = GetRelativePath(folderPath, filePath);

                    // Create entry name preserving folder structure
                    // e.g., "MyFolder/SubFolder/file.txt"
                    string entryName = Path.Combine(folderName, relativePath).Replace(Path.DirectorySeparatorChar, '/');

                    archive.CreateEntryFromFile(filePath, entryName, CompressionLevel.Optimal);

                    processedItems++;
                    progress?.Report((float)processedItems / totalItems);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Error adding file {filePath} to zip: {ex.Message}");
                }
            }

            // Add empty directories
            string[] directories = Directory.GetDirectories(folderPath, "*", SearchOption.AllDirectories);
            foreach (string dirPath in directories)
            {
                ct.ThrowIfCancellationRequested();

                // Only add empty directories
                if (Directory.GetFiles(dirPath).Length != 0 || Directory.GetDirectories(dirPath).Length != 0) continue;
                try
                {
                    string relativePath = GetRelativePath(folderPath, dirPath);
                    string entryName = Path.Combine(folderName, relativePath)
                                           .Replace(Path.DirectorySeparatorChar, '/') + "/";
                    archive.CreateEntry(entryName);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Error adding empty directory {dirPath} to zip: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Get relative path from base path to target path
        /// </summary>
        private static string GetRelativePath(string basePath, string targetPath)
        {
            // Normalize paths
            basePath = Path.GetFullPath(basePath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            targetPath = Path.GetFullPath(targetPath);

            // Get relative path
            if (targetPath.StartsWith(basePath))
            {
                return targetPath.Substring(basePath.Length)
                                 .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }

            return Path.GetFileName(targetPath);
        }

        /// <summary>
        /// Count total files in a folder (recursively)
        /// </summary>
        private static int GetFileCount(string folderPath)
        {
            try
            {
                return Directory.GetFiles(folderPath, "*", SearchOption.AllDirectories).Length;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error counting files in {folderPath}: {ex.Message}");
                return 0;
            }
        }

        /// <summary>
        /// Clean up temporary files
        /// </summary>
        public void CleanupTempFiles()
        {
            try
            {
                if (!Directory.Exists(tempDirectory)) return;
                // The Uploads folder is dedicated to created upload archives, so every zip here is
                // a temporary artifact regardless of its (convention-based) file name.
                string[] files = Directory.GetFiles(tempDirectory, "*.zip");
                foreach (string file in files)
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"Could not delete temp file {file}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error cleaning up temp files: {ex}");
            }
        }
    }
}
