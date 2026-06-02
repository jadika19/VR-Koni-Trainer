using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using VR_Koni.Core;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
using VR_Koni.Features.DataTransfer.Data.Export;
using VR_Koni.Features.DataTransfer.Shared;

namespace VR_Koni.Features.DataTransfer.Data.Upload
{
    /// <summary>
    /// Orchestrates the complete upload pipeline:
    ///   1. Export Excel to temp directory (0–20%)
    ///   2. Collect files for upload (20–25%)
    ///   3. Create ZIP archive (25–50%)
    ///   4. Upload to provider (50–100%)
    /// 
    /// Extracted from MainMenuAdminView.OnConfirmUpload().
    /// 
    /// Dependencies:
    /// - IExcelExportService for step 1 (no duplication of export logic)
    /// - UploadManager for steps 2–3 (existing class, not refactored)
    /// - dbPath for the SQLite file path
    /// - surgeryDataPath for the surgery data folder
    /// - IDatabaseService for upload preparation
    /// - IReviewPackageManifestSerializer to write manifest.json into the package
    /// </summary>
    public class UploadOrchestrator : IUploadOrchestrator
    {
        private readonly IExcelExportService excelExportService;
        private readonly UploadManager uploadManager;
        private readonly string dbPath;
        private readonly string surgeryDataPath;
        private readonly IDatabaseService databaseService;
        private readonly IReviewPackageManifestSerializer manifestSerializer;

        protected UploadOrchestrator(
            IExcelExportService excelExportService,
            UploadManager uploadManager,
            string dbPath,
            string surgeryDataPath,
            IDatabaseService databaseService,
            IReviewPackageManifestSerializer manifestSerializer)
        {
            this.excelExportService = excelExportService;
            this.uploadManager = uploadManager;
            this.dbPath = dbPath;
            this.surgeryDataPath = surgeryDataPath;
            this.databaseService = databaseService;
            this.manifestSerializer = manifestSerializer;
        }

        /// <summary>
        /// Runs the full upload workflow: export Excel, collect database and surgery assets,
        /// create a zip package, upload through the selected provider, and clean temporary files.
        /// </summary>
        public async Task<ExportResult> UploadAsync(
            IUploadProvider provider,
            IProgress<ExportProgress> progress = null,
            CancellationToken ct = default)
        {
            string tempExcelPath = null;
            string tempManifestPath = null;

            try
            {
                // ─── Step 1: Export Excel to temp (0–20%) ───────────────────

                progress?.Report(new ExportProgress(
                    ExportPhase.Exporting, 0f, "PhaseExporting"));

                ct.ThrowIfCancellationRequested();

                string tempDir = Application.persistentDataPath;

                // Map the export service's 0–100% to our 0–20% range
                Progress<ExportProgress> exportProgress = new(p =>
                {
                    float mapped = p.Percent * 0.2f;
                    progress?.Report(new ExportProgress(
                                                        ExportPhase.Exporting, mapped, p.StatusMessageKey));
                });

                ExportResult exportResult = await excelExportService.ExportAsync(
                    tempDir, null, exportProgress, ct);

                if (!exportResult.Success)
                    return exportResult;

                tempExcelPath = exportResult.FilePath;
                ct.ThrowIfCancellationRequested();

                // ─── Step 2: Collect files (20–25%) ────────────────────────

                progress?.Report(new ExportProgress(
                    ExportPhase.Preparing, 20f, "PhasePreparing"));

                ct.ThrowIfCancellationRequested();

                // Stamp device id and upload time once, so the manifest and the package file name agree.
                string deviceId = SystemInfo.deviceUniqueIdentifier;
                DateTime uploadedAtUtc = DateTime.UtcNow;
                tempManifestPath = WriteManifest(deviceId, uploadedAtUtc);

                uploadManager.ClearFiles();
                uploadManager.AddFile(tempExcelPath);
                uploadManager.AddFile(dbPath);
                uploadManager.AddFolder(surgeryDataPath);
                uploadManager.AddFile(tempManifestPath);

                await databaseService.PrepareForUploadAsync();

                progress?.Report(new ExportProgress(
                    ExportPhase.Preparing, 25f, "PhasePreparing"));

                ct.ThrowIfCancellationRequested();

                // ─── Step 3: Create ZIP (25–50%) ───────────────────────────

                progress?.Report(new ExportProgress(
                    ExportPhase.Zipping, 25f, "PhaseZipping"));

                Progress<float> zipProgress = new(value =>
                {
                    if (ct.IsCancellationRequested)
                        return;

                    float mapped = 25f + value * 25f;
                    progress?.Report(new ExportProgress(
                                                        ExportPhase.Zipping, mapped, "PhaseZipping"));
                });

                string packageFileName = ReviewPackageFileName.Build(deviceId, uploadedAtUtc);
                string zipPath = await uploadManager.CreateZipAsync(zipProgress, ct, packageFileName);

                ct.ThrowIfCancellationRequested();

                // ─── Step 4: Upload (50–100%) ──────────────────────────────

                progress?.Report(new ExportProgress(
                    ExportPhase.Uploading, 50f, "PhaseUploading"));

                Progress<float> uploadProgress = new(value =>
                {
                    if (ct.IsCancellationRequested)
                        return;

                    float mapped = 50f + value * 50f;
                    progress?.Report(new ExportProgress(
                                                        ExportPhase.Uploading, mapped, "PhaseUploading"));
                });

                TransferResult uploadResult = await provider.UploadAsync(zipPath, uploadProgress, ct);

                ct.ThrowIfCancellationRequested();

                progress?.Report(new ExportProgress(
                    ExportPhase.Uploading, 100f, "PhaseUploading"));

                if (!uploadResult.Success)
                {
                    return ExportResult.FailWithKey(
                        GetTransferResultMessageKey(uploadResult.Code),
                        uploadResult.DetailMessage);
                }

                if (!string.IsNullOrEmpty(uploadResult.TransferUrl))
                    Debug.Log($"Upload URL: {uploadResult.TransferUrl}");

                return ExportResult.Ok(zipPath);

            }
            catch (OperationCanceledException)
            {
                Debug.Log("Upload cancelled.");
                return ExportResult.Cancel();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Upload error: {ex.Message}\n{ex.StackTrace}");
                return ExportResult.Fail(ex.Message);
            }
            finally
            {
                // Cleanup temp files
                uploadManager.CleanupTempFiles();
                CleanupTempFile(tempExcelPath);
                CleanupTempFile(tempManifestPath);
            }
        }

        private string WriteManifest(string deviceId, DateTime createdAtUtc)
        {
            ReviewPackageManifest manifest = new()
            {
                SchemaVersion = ReviewPackageContract.MANIFEST_SCHEMA_VERSION,
                PackageId = Guid.NewGuid().ToString("N"),
                DeviceId = deviceId,
                DeviceName = SystemInfo.deviceModel,
                AppVersion = Application.version,
                CreatedAtUtc = createdAtUtc,
                DbFileName = Path.GetFileName(dbPath),
                SurgeriesFolderName = Path.GetFileName(surgeryDataPath),
                SurgeryCount = CountSurgeries()
            };

            string manifestPath = Path.Combine(
                Application.temporaryCachePath, ReviewPackageContract.MANIFEST_FILE_NAME);
            manifestSerializer.Write(manifest, manifestPath);
            return manifestPath;
        }

        private int CountSurgeries()
        {
            if (string.IsNullOrEmpty(surgeryDataPath) || !Directory.Exists(surgeryDataPath))
                return 0;

            return Directory.GetDirectories(surgeryDataPath).Length;
        }

        private static void CleanupTempFile(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;

            try
            {
                File.Delete(path);
                Debug.Log($"Deleted temporary file: {path}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Could not delete temporary file: {ex.Message}");
            }
        }

        private static string GetTransferResultMessageKey(TransferResultCode code) =>
            code switch
            {
                TransferResultCode.Success => "NextcloudUploadSuccess",
                TransferResultCode.Failed => "NextcloudUploadFailed",
                TransferResultCode.Error => "NextcloudUploadError",
                TransferResultCode.ProviderNotReady => "NextcloudErrorProviderNotReady",
                TransferResultCode.FileNotFound => "NextcloudErrorFileNotFound",
                _ => "NextcloudUploadFailed"
            };
    }
}
