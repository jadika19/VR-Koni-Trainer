using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;
using VR_Koni.Export.Domain;
using VR_Koni.Export.Services;
using VR_Koni.Export.ViewModels;
using VR_Koni.UI.Common.Scripts.Components.Dialog;
using VR_Koni.UI.Views.MainMenu.SubViews.Admin.Scripts;
using VR_Koni.UserData.Export;

namespace VR_Koni.Export.Views
{
    /// <summary>
    /// Orchestrates the export/upload dialog flow:
    ///   Confirmation → Progress (with cancel) → Result
    /// 
    /// This is NOT a presenter — it does not wire buttons or own UI references.
    /// The owning IUIView (MainMenuAdminView) calls StartExportFlow / StartUploadFlow
    /// in response to button clicks, and passes the dialogLayer where Dialogs are shown.
    /// 
    /// Responsibilities:
    ///   - Dialog lifecycle (show/dismiss, one dialog at a time)
    ///   - CancellationTokenSource lifecycle
    ///   - Progress bridging: IProgress → ViewModel + ProgressContent
    ///   - Result routing: ExportResult → success/failure/cancelled dialog
    /// 
    /// Without vContainer: created via ExportFactory.Create().
    /// With vContainer: registered as Singleton, injected into the presenter.
    /// </summary>
    public class ExportFlowController : IDisposable
    {
        private readonly IExcelExportService exportService;
        private readonly IUploadOrchestrator uploadOrchestrator;
        private readonly ExportViewModel viewModel;

        private VisualElement dialogLayer;
        private Dialog currentDialog;
        private CancellationTokenSource cts;

        /// <summary>
        /// True while an export or upload operation is in progress.
        /// The owning presenter should check this to guard against double-clicks.
        /// </summary>
        public bool IsRunning => viewModel.IsRunning;

        public ExportFlowController(
            IExcelExportService exportService,
            IUploadOrchestrator uploadOrchestrator,
            ExportViewModel viewModel)
        {
            this.exportService = exportService;
            this.uploadOrchestrator = uploadOrchestrator;
            this.viewModel = viewModel;
        }

        // ═════════════════════════════════════════════════════════════════
        //  Public API — called by the owning IUIView
        // ═════════════════════════════════════════════════════════════════

        /// <summary>
        /// Starts the Excel export flow: Confirmation → Folder dialog → Progress → Result.
        /// </summary>
        /// <param name="targetLayer">
        /// VisualElement where Dialog overlays are added (typically UIDocument root).
        /// </param>
        public void StartExportFlow(VisualElement targetLayer)
        {
            dialogLayer = targetLayer;

            ShowDialog(ExportDialogFactory.CreateExportConfirmation(
                onConfirm: () => _ = RunExportAsync(),
                onCancel: DismissDialog));
        }

        /// <summary>
        /// Starts the upload flow: Confirmation → Progress (export+zip+upload) → Result.
        /// </summary>
        /// <param name="provider">The currently selected upload provider. Must be ready.</param>
        /// <param name="targetLayer">
        /// VisualElement where Dialog overlays are added (typically UIDocument root).
        /// </param>
        public void StartUploadFlow(IUploadProvider provider, VisualElement targetLayer)
        {
            dialogLayer = targetLayer;

            ShowDialog(ExportDialogFactory.CreateUploadConfirmation(
                onConfirm: () => _ = RunUploadAsync(provider),
                onCancel: DismissDialog));
        }

        public void Dispose()
        {
            CancelAndDisposeCts();
            DismissDialog();
        }

        // ═════════════════════════════════════════════════════════════════
        //  Export flow
        // ═════════════════════════════════════════════════════════════════

        private async Task RunExportAsync()
        {
            viewModel.Reset();
            CancelAndDisposeCts();
            cts = new CancellationTokenSource();

            ProgressContent progressContent = new ProgressContent();
            ShowDialog(ExportDialogFactory.CreateProgressDialog(
                progressContent, OnCancelClicked));

            try
            {
                string targetDir = await CustomDialogBox.OpenSaveFolderDialogAsync();
                if (string.IsNullOrEmpty(targetDir))
                {
                    viewModel.Reset();
                    DismissDialog();
                    return;
                }

                Progress<ExportProgress> progress = CreateProgressHandler(progressContent, cts.Token);

                ExportResult result = await exportService.ExportAsync(
                    targetDir, progress, cts.Token);

                HandleResult(result, isUpload: false);
            }
            catch (OperationCanceledException)
            {
                viewModel.SetCancelled();
                ShowDialog(ExportDialogFactory.CreateExportCancelled(DismissDialog));
            }
            catch (Exception ex)
            {
                Debug.LogError($"Export error: {ex}");
                viewModel.SetFailed(ex.Message);
                ShowDialog(ExportDialogFactory.CreateExportFailed(ex.Message, DismissDialog));
            }
        }

        // ═════════════════════════════════════════════════════════════════
        //  Upload flow
        // ═════════════════════════════════════════════════════════════════

        private async Task RunUploadAsync(IUploadProvider provider)
        {
            viewModel.Reset();
            CancelAndDisposeCts();
            cts = new CancellationTokenSource();

            ProgressContent progressContent = new ProgressContent();
            ShowDialog(ExportDialogFactory.CreateProgressDialog(
                progressContent, OnCancelClicked));

            try
            {
                Progress<ExportProgress> progress = CreateProgressHandler(progressContent, cts.Token);

                ExportResult result = await uploadOrchestrator.UploadAsync(
                    provider, progress, cts.Token);

                HandleResult(result, isUpload: true);
            }
            catch (OperationCanceledException)
            {
                viewModel.SetCancelled();
                ShowDialog(ExportDialogFactory.CreateUploadCancelled(DismissDialog));
            }
            catch (Exception ex)
            {
                Debug.LogError($"Upload error: {ex}");
                viewModel.SetFailed(ex.Message);
                ShowDialog(ExportDialogFactory.CreateUploadFailed(ex.Message, DismissDialog));
            }
        }

        // ═════════════════════════════════════════════════════════════════
        //  Result handling
        // ═════════════════════════════════════════════════════════════════

        private void HandleResult(ExportResult result, bool isUpload)
        {
            if (result.Success)
            {
                viewModel.SetSuccess(result.FilePath);
                ShowDialog(isUpload
                    ? ExportDialogFactory.CreateUploadSuccess(DismissDialog)
                    : ExportDialogFactory.CreateExportSuccess(DismissDialog));
            }
            else if (result.IsCancelled)
            {
                viewModel.SetCancelled();
                ShowDialog(isUpload
                    ? ExportDialogFactory.CreateUploadCancelled(DismissDialog)
                    : ExportDialogFactory.CreateExportCancelled(DismissDialog));
            }
            else
            {
                viewModel.SetFailed(result.ErrorMessage);
                ShowDialog(isUpload
                    ? ExportDialogFactory.CreateUploadFailed(result.ErrorMessage, DismissDialog)
                    : ExportDialogFactory.CreateExportFailed(result.ErrorMessage, DismissDialog));
            }
        }

        // ═════════════════════════════════════════════════════════════════
        //  Progress
        // ═════════════════════════════════════════════════════════════════

        private Progress<ExportProgress> CreateProgressHandler(ProgressContent progressContent, CancellationToken ct)
        {
            return new Progress<ExportProgress>(p =>
            {
                // Ignore late progress reports from a cancelled operation
                if (ct.IsCancellationRequested) return;

                viewModel.SetProgress(p);

                string statusText = ResolveStatusMessage(p.StatusMessageKey);
                progressContent.UpdateProgress(p.Percent, statusText);
            });
        }

        private static string ResolveStatusMessage(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;

            try
            {
                StringTable table = UnityEngine.Localization.Settings.LocalizationSettings
                                               .StringDatabase?.GetTable("Export");
                StringTableEntry entry = table?.GetEntry(key);
                return entry?.GetLocalizedString() ?? key;
            }
            catch
            {
                return key;
            }
        }

        // ═════════════════════════════════════════════════════════════════
        //  Dialog management
        // ═════════════════════════════════════════════════════════════════

        private void ShowDialog(Dialog dialog)
        {
            DismissDialog();
            currentDialog = dialog;
            dialogLayer?.Add(currentDialog);
        }

        private void DismissDialog()
        {
            currentDialog?.RemoveFromHierarchy();
            currentDialog = null;
        }

        // ═════════════════════════════════════════════════════════════════
        //  Cancellation
        // ═════════════════════════════════════════════════════════════════

        private void OnCancelClicked()
        {
            cts?.Cancel();
        }

        private void CancelAndDisposeCts()
        {
            if (cts != null)
            {
                if (!cts.IsCancellationRequested)
                    cts.Cancel();
                cts.Dispose();
                cts = null;
            }
        }
    }
}
