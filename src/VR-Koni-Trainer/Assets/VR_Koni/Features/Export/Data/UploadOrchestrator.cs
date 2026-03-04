using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using VR_Koni.UI.Views.MainMenu.SubViews.Admin.Scripts;

namespace VR_Koni.Features.Export.Data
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
    /// - Func&lt;string&gt; dbPathProvider for DB file path
    /// - Func&lt;string&gt; surgeryDataPathProvider for surgery data folder
    /// - Func&lt;Task&gt; prepareForUpload for DataManager.PrepareForUpload()
    /// 
    /// When vContainer + repositories are introduced, replace the Funcs
    /// with proper injected services.
    /// </summary>
    public class UploadOrchestrator : IUploadOrchestrator
    {
        private readonly IExcelExportService excelExportService;
        private readonly UploadManager uploadManager;
        private readonly Func<string> dbPathProvider;
        private readonly Func<string> surgeryDataPathProvider;
        private readonly Func<Task> prepareForUpload;

        /// <summary>
        /// Creates a new UploadOrchestrator.
        /// 
        /// Wire without vContainer as:
        ///   new UploadOrchestrator(
        ///       excelExportService,
        ///       new UploadManager(),
        ///       () => DataManager.dbPath,
        ///       () => DataManager.surgeryDataPath,
        ///       () => DataManager.Instance.PrepareForUpload())
        /// </summary>
        public UploadOrchestrator(
            IExcelExportService excelExportService,
            UploadManager uploadManager,
            Func<string> dbPathProvider,
            Func<string> surgeryDataPathProvider,
            Func<Task> prepareForUpload)
        {
            this.excelExportService = excelExportService;
            this.uploadManager = uploadManager;
            this.dbPathProvider = dbPathProvider;
            this.surgeryDataPathProvider = surgeryDataPathProvider;
            this.prepareForUpload = prepareForUpload;
        }

        public async Task<ExportResult> UploadAsync(
            IUploadProvider provider,
            IProgress<ExportProgress> progress = null,
            CancellationToken ct = default)
        {
            string tempExcelPath = null;

            try
            {
                // ─── Step 1: Export Excel to temp (0–20%) ───────────────────

                progress?.Report(new ExportProgress(
                    ExportPhase.Exporting, 0f, "PhaseExporting"));

                ct.ThrowIfCancellationRequested();

                string tempDir = Application.persistentDataPath;

                // Map the export service's 0–100% to our 0–20% range
                Progress<ExportProgress> exportProgress = new Progress<ExportProgress>(p =>
                {
                    float mapped = p.Percent * 0.2f;
                    progress?.Report(new ExportProgress(
                                                        ExportPhase.Exporting, mapped, p.StatusMessageKey));
                });

                ExportResult exportResult = await excelExportService.ExportAsync(
                    tempDir, exportProgress, ct);

                if (!exportResult.Success)
                    return exportResult;

                tempExcelPath = exportResult.FilePath;
                ct.ThrowIfCancellationRequested();

                // ─── Step 2: Collect files (20–25%) ────────────────────────

                progress?.Report(new ExportProgress(
                    ExportPhase.Preparing, 20f, "PhasePreparing"));

                ct.ThrowIfCancellationRequested();

                uploadManager.ClearFiles();
                uploadManager.AddFile(tempExcelPath);
                uploadManager.AddFile(dbPathProvider());
                uploadManager.AddFolder(surgeryDataPathProvider());

                await prepareForUpload();

                progress?.Report(new ExportProgress(
                    ExportPhase.Preparing, 25f, "PhasePreparing"));

                ct.ThrowIfCancellationRequested();

                // ─── Step 3: Create ZIP (25–50%) ───────────────────────────

                progress?.Report(new ExportProgress(
                    ExportPhase.Zipping, 25f, "PhaseZipping"));

                Progress<float> zipProgress = new Progress<float>(value =>
                {
                    ct.ThrowIfCancellationRequested();
                    float mapped = 25f + value * 25f;
                    progress?.Report(new ExportProgress(
                                                        ExportPhase.Zipping, mapped, "PhaseZipping"));
                });

                string zipPath = await uploadManager.CreateZipAsync(zipProgress);

                ct.ThrowIfCancellationRequested();

                // ─── Step 4: Upload (50–100%) ──────────────────────────────

                progress?.Report(new ExportProgress(
                    ExportPhase.Uploading, 50f, "PhaseUploading"));

                Progress<float> uploadProgress = new Progress<float>(value =>
                {
                    ct.ThrowIfCancellationRequested();
                    float mapped = 50f + value * 50f;
                    progress?.Report(new ExportProgress(
                                                        ExportPhase.Uploading, mapped, "PhaseUploading"));
                });

                UploadResult uploadResult = await provider.UploadAsync(zipPath, uploadProgress);

                ct.ThrowIfCancellationRequested();

                progress?.Report(new ExportProgress(
                    ExportPhase.Uploading, 100f, "PhaseUploading"));

                if (uploadResult.Success)
                {
                    if (!string.IsNullOrEmpty(uploadResult.UploadUrl))
                        Debug.Log($"Upload URL: {uploadResult.UploadUrl}");

                    return ExportResult.Ok(zipPath);
                }

                return ExportResult.Fail(uploadResult.Message);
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
            }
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
    }
}
