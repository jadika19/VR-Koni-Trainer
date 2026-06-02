using System;
using System.IO;
using VR_Koni.Core;
using VR_Koni.Domain;

namespace VR_Koni.Features.DataTransfer.Data.Import
{
    /// <summary>
    /// Builds a <see cref="ReviewDataSource"/> from a committed review-package directory.
    /// Shared by the import pipeline (after commit) and the startup registry (rescan) so both
    /// produce identical sources for the same package layout. See <see cref="ReviewPackageContract"/>.
    /// </summary>
    public static class ReviewDataSourceFactory
    {
        /// <summary>
        /// Creates a Downloaded review source rooted at <paramref name="packageDirectory"/>.
        /// FilePath points at the extracted SQLite file; RootPath points at the package folder so
        /// surgery assets resolve relative to it. Manifest values are used when present, otherwise the
        /// supplied fallbacks (e.g. values parsed from the remote file name) are applied.
        /// </summary>
        public static ReviewDataSource CreateDownloaded(
            string packageDirectory,
            ReviewPackageManifest manifest,
            string fallbackName,
            DateTime? fallbackUploadedAt)
        {
            string dbFileName = manifest != null && !string.IsNullOrEmpty(manifest.DbFileName)
                ? manifest.DbFileName
                : ReviewPackageContract.DEFAULT_DB_FILE_NAME;

            string name = manifest != null && !string.IsNullOrEmpty(manifest.DeviceName)
                ? manifest.DeviceName
                : fallbackName;

            return new ReviewDataSource
            {
                Name = name,
                FilePath = Path.Combine(packageDirectory, dbFileName),
                RootPath = packageDirectory,
                SourceType = ReviewDataSourceType.Downloaded,
                DeviceId = manifest?.DeviceId,
                UploadedAt = manifest?.CreatedAtUtc ?? fallbackUploadedAt
            };
        }
    }
}
