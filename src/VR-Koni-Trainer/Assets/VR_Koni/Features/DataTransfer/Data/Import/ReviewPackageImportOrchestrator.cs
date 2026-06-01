using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
using VR_Koni.Features.DataTransfer.Shared;

namespace VR_Koni.Features.DataTransfer.Data.Import
{
    /// <summary>
    /// Orchestrates the review-package import pipeline:
    ///   1. Download the package archive (0–50%)
    ///   2. Extract into a staging directory (50–75%)
    ///   3. Read the manifest and validate the package (75–85%)
    ///   4. Commit into the review-packages directory (85–100%)
    ///
    /// Returns a ReviewDataSource describing the imported package. It does NOT register or
    /// activate the source; the caller decides when to do so.
    ///
    /// Dependencies:
    /// - PackageExtractor for step 2
    /// - IReviewPackageManifestSerializer to read manifest.json (tolerant of legacy packages)
    /// - IReviewPackageValidator for step 3
    /// - reviewPackagesRoot for the committed-package destination root
    /// </summary>
    public class ReviewPackageImportOrchestrator : IImportOrchestrator
    {
        private const string DefaultDbFileName = "koni.sqlite";
        private const string DefaultSurgeriesFolderName = "surgeries";
        private const string ManifestFileName = "manifest.json";

        private readonly PackageExtractor extractor;
        private readonly IReviewPackageManifestSerializer manifestSerializer;
        private readonly IReviewPackageValidator validator;
        private readonly string reviewPackagesRoot;

        protected ReviewPackageImportOrchestrator(
            PackageExtractor extractor,
            IReviewPackageManifestSerializer manifestSerializer,
            IReviewPackageValidator validator,
            string reviewPackagesRoot)
        {
            this.extractor = extractor;
            this.manifestSerializer = manifestSerializer;
            this.validator = validator;
            this.reviewPackagesRoot = reviewPackagesRoot;
        }

        /// <summary>
        /// Downloads, extracts, validates, and commits the selected remote package, then returns
        /// the resulting review data source.
        /// </summary>
        public async Task<ImportResult> ImportAsync(
            IDownloadProvider provider,
            RemotePackageInfo package,
            IProgress<ImportProgress> progress = null,
            CancellationToken ct = default)
        {
            if (provider == null)
                return ImportResult.FailWithKey("ReviewImportErrorProviderMissing");

            if (package == null || string.IsNullOrEmpty(package.FileName))
                return ImportResult.FailWithKey("ReviewImportErrorPackageMissing");

            string tempZipPath = null;
            string stagingDir = null;

            try
            {
                // ─── Step 1: Download (0–50%) ──────────────────────────────

                progress?.Report(new ImportProgress(ImportPhase.Downloading, 0f, "PhaseDownloading"));
                ct.ThrowIfCancellationRequested();

                tempZipPath = Path.Combine(
                    Application.temporaryCachePath, $"review-import-{Guid.NewGuid():N}.zip");

                Progress<float> downloadProgress = new(value =>
                {
                    if (ct.IsCancellationRequested)
                        return;

                    progress?.Report(new ImportProgress(
                        ImportPhase.Downloading, value * 50f, "PhaseDownloading"));
                });

                TransferResult downloadResult =
                    await provider.DownloadAsync(package, tempZipPath, downloadProgress, ct);

                if (!downloadResult.Success)
                    return ImportResult.FailWithKey(
                        GetTransferResultMessageKey(downloadResult.Code), downloadResult.DetailMessage);

                ct.ThrowIfCancellationRequested();

                // ─── Step 2: Extract (50–75%) ──────────────────────────────

                progress?.Report(new ImportProgress(ImportPhase.Extracting, 50f, "PhaseExtracting"));

                stagingDir = Path.Combine(
                    Application.temporaryCachePath, $"review-import-staging-{Guid.NewGuid():N}");

                Progress<float> extractProgress = new(value =>
                {
                    if (ct.IsCancellationRequested)
                        return;

                    progress?.Report(new ImportProgress(
                        ImportPhase.Extracting, 50f + value * 25f, "PhaseExtracting"));
                });

                await extractor.ExtractAsync(tempZipPath, stagingDir, extractProgress, ct);
                ct.ThrowIfCancellationRequested();

                // ─── Step 3: Read manifest + validate (75–85%) ─────────────

                progress?.Report(new ImportProgress(ImportPhase.Validating, 75f, "PhaseValidating"));

                bool hasManifest = manifestSerializer.TryRead(
                    Path.Combine(stagingDir, ManifestFileName), out ReviewPackageManifest manifest);

                string dbFileName = hasManifest && !string.IsNullOrEmpty(manifest.DbFileName)
                    ? manifest.DbFileName
                    : DefaultDbFileName;
                string surgeriesFolderName = hasManifest && !string.IsNullOrEmpty(manifest.SurgeriesFolderName)
                    ? manifest.SurgeriesFolderName
                    : DefaultSurgeriesFolderName;

                ReviewPackageValidationResult validation =
                    validator.Validate(stagingDir, dbFileName, surgeriesFolderName);

                if (!validation.IsValid)
                    return ImportResult.FailWithKey(validation.ErrorMessageKey, validation.ErrorDetail);

                ct.ThrowIfCancellationRequested();

                // ─── Step 4: Commit (85–100%) ──────────────────────────────

                progress?.Report(new ImportProgress(ImportPhase.Committing, 85f, "PhaseCommitting"));

                string packageId = hasManifest && !string.IsNullOrEmpty(manifest.PackageId)
                    ? manifest.PackageId
                    : Guid.NewGuid().ToString("N");

                string finalDir = Path.Combine(reviewPackagesRoot, packageId);
                CommitDirectory(stagingDir, finalDir);
                stagingDir = null;

                ReviewDataSource source = BuildReviewDataSource(
                    finalDir, dbFileName, hasManifest ? manifest : null, package);

                progress?.Report(new ImportProgress(ImportPhase.Success, 100f, "PhaseSuccess"));
                return ImportResult.Ok(source);
            }
            catch (OperationCanceledException)
            {
                Debug.Log("Review-package import cancelled.");
                return ImportResult.Cancel();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Review-package import error: {ex.Message}\n{ex.StackTrace}");
                return ImportResult.Fail(ex.Message);
            }
            finally
            {
                CleanupFile(tempZipPath);
                CleanupDirectory(stagingDir);
            }
        }

        private static ReviewDataSource BuildReviewDataSource(
            string finalDir,
            string dbFileName,
            ReviewPackageManifest manifest,
            RemotePackageInfo package)
        {
            string name = manifest != null && !string.IsNullOrEmpty(manifest.DeviceName)
                ? manifest.DeviceName
                : Path.GetFileNameWithoutExtension(package.FileName);

            return new ReviewDataSource
            {
                Name = name,
                FilePath = Path.Combine(finalDir, dbFileName),
                RootPath = finalDir,
                SourceType = ReviewDataSourceType.Downloaded,
                DeviceId = manifest?.DeviceId,
                UploadedAt = manifest?.CreatedAtUtc ?? package.LastModifiedUtc
            };
        }

        private static void CommitDirectory(string sourceDir, string destinationDir)
        {
            if (Directory.Exists(destinationDir))
                Directory.Delete(destinationDir, true);

            string parent = Path.GetDirectoryName(destinationDir);
            if (!string.IsNullOrEmpty(parent))
                Directory.CreateDirectory(parent);

            try
            {
                Directory.Move(sourceDir, destinationDir);
            }
            catch (IOException)
            {
                CopyDirectory(sourceDir, destinationDir);
                Directory.Delete(sourceDir, true);
            }
        }

        private static void CopyDirectory(string sourceDir, string destinationDir)
        {
            Directory.CreateDirectory(destinationDir);

            foreach (string file in Directory.GetFiles(sourceDir))
                File.Copy(file, Path.Combine(destinationDir, Path.GetFileName(file)), true);

            foreach (string directory in Directory.GetDirectories(sourceDir))
                CopyDirectory(directory, Path.Combine(destinationDir, Path.GetFileName(directory)));
        }

        private static void CleanupFile(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return;

            try
            {
                File.Delete(path);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Could not delete temporary file: {ex.Message}");
            }
        }

        private static void CleanupDirectory(string path)
        {
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path))
                return;

            try
            {
                Directory.Delete(path, true);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Could not delete temporary directory: {ex.Message}");
            }
        }

        private static string GetTransferResultMessageKey(TransferResultCode code) =>
            code switch
            {
                TransferResultCode.Success => "NextcloudDownloadSuccess",
                TransferResultCode.Failed => "NextcloudDownloadFailed",
                TransferResultCode.Error => "NextcloudDownloadError",
                TransferResultCode.ProviderNotReady => "NextcloudErrorProviderNotReady",
                TransferResultCode.FileNotFound => "NextcloudErrorFileNotFound",
                _ => "NextcloudDownloadFailed"
            };
    }
}
