using System;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;

namespace VR_Koni.Features.DataTransfer.Data.Import
{
    /// <summary>
    /// Extracts a downloaded review-package zip into a target directory.
    /// Guards against Zip-Slip by rejecting entries that resolve outside the destination root.
    /// </summary>
    public class PackageExtractor
    {
        /// <summary>
        /// Extracts the archive at <paramref name="zipPath"/> into <paramref name="destinationDirectory"/>.
        /// Existing files are overwritten. Progress is reported per archive entry.
        /// </summary>
        public async Task ExtractAsync(
            string zipPath,
            string destinationDirectory,
            IProgress<float> progress = null,
            CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(zipPath) || !File.Exists(zipPath))
                throw new FileNotFoundException("Package archive not found.", zipPath);

            await Task.Run(() =>
            {
                ct.ThrowIfCancellationRequested();

                Directory.CreateDirectory(destinationDirectory);
                string destinationRoot = Path.GetFullPath(destinationDirectory);

                using ZipArchive archive = ZipFile.OpenRead(zipPath);

                int totalEntries = archive.Entries.Count;
                int processedEntries = 0;

                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    ct.ThrowIfCancellationRequested();

                    string targetPath = ResolveSafeTargetPath(destinationRoot, entry.FullName);

                    if (IsDirectoryEntry(entry))
                    {
                        Directory.CreateDirectory(targetPath);
                    }
                    else
                    {
                        string parent = Path.GetDirectoryName(targetPath);
                        if (!string.IsNullOrEmpty(parent))
                            Directory.CreateDirectory(parent);

                        entry.ExtractToFile(targetPath, overwrite: true);
                    }

                    processedEntries++;
                    if (totalEntries > 0)
                        progress?.Report((float)processedEntries / totalEntries);
                }
            }, ct).ConfigureAwait(false);

            progress?.Report(1.0f);
        }

        private static bool IsDirectoryEntry(ZipArchiveEntry entry) =>
            entry.FullName.EndsWith("/") || string.IsNullOrEmpty(entry.Name);

        private static string ResolveSafeTargetPath(string destinationRoot, string entryFullName)
        {
            string combined = Path.GetFullPath(Path.Combine(destinationRoot, entryFullName));

            string rootWithSeparator =
                destinationRoot.EndsWith(Path.DirectorySeparatorChar.ToString())
                    ? destinationRoot
                    : destinationRoot + Path.DirectorySeparatorChar;

            if (!combined.StartsWith(rootWithSeparator, StringComparison.Ordinal))
                throw new IOException($"Zip entry is outside the destination directory: {entryFullName}");

            return combined;
        }
    }
}
