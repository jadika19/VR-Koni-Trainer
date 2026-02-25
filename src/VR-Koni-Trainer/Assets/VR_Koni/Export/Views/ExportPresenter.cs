using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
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
    /// Orchestrates the complete export/upload flow:
    ///   Button click → Confirmation dialog → Progress dialog → Result dialog
    /// 
    /// Owns the Dialog lifecycle (show/dismiss) and the CancellationTokenSource.
    /// Delegates actual work to IExcelExportService and IUploadOrchestrator.
    /// 
    /// Without vContainer, create via ExportFactory.Create().
    /// With vContainer, register as entry point in ExportLifetimeScope.
    /// </summary>
    public class ExportPresenter : IDisposable
    {
        private readonly IExcelExportService exportService;
        private readonly IUploadOrchestrator uploadOrchestrator;
        private readonly ExportViewModel viewModel;
        private readonly Func<IUploadProvider> selectedProviderAccessor;

        private VisualElement dialogLayer;
        private Dialog currentDialog;
        private CancellationTokenSource cts;

        // Button references — wired via Setup()
        private Button exportButton;
        private Button uploadButton;

        /// <summary>
        /// Creates a new ExportPresenter.
        /// 
        /// <paramref name="selectedProviderAccessor"/> returns the currently selected
        /// IUploadProvider from the admin UI, or null if none is selected.
        /// This keeps the Presenter decoupled from provider selection UI.
        /// </summary>
        public ExportPresenter(
            IExcelExportService exportService,
            IUploadOrchestrator uploadOrchestrator,
            ExportViewModel viewModel,
            Func<IUploadProvider> selectedProviderAccessor)
        {
            this.exportService = exportService;
            this.uploadOrchestrator = uploadOrchestrator;
            this.viewModel = viewModel;
            this.selectedProviderAccessor = selectedProviderAccessor;
        }

        // ═════════════════════════════════════════════════════════════════
        //  Setup / Teardown
        // ═════════════════════════════════════════════════════════════════

        /// <summary>
        /// Wires the presenter to UI elements found under the given root.
        /// Call this from the admin view's SetupVisualElements().
        /// 
        /// Expected elements:
        ///   Button "ExportStatisticsButton"
        ///   Button "UploadButton"
        /// 
        /// The dialogLayer is the overlay container where Dialogs are added.
        /// Typically the root of the UIDocument.
        /// </summary>
        public void Setup(VisualElement adminRoot, VisualElement dialogLayer)
        {
            this.dialogLayer = dialogLayer;

            exportButton = adminRoot.Q<Button>("ExportStatisticsButton");
            uploadButton = adminRoot.Q<Button>("UploadButton");

            if (exportButton != null)
                exportButton.clicked += OnExportClicked;

            if (uploadButton != null)
                uploadButton.clicked += OnUploadClicked;
        }

        public void Dispose()
        {
            if (exportButton != null)
                exportButton.clicked -= OnExportClicked;

            if (uploadButton != null)
                uploadButton.clicked -= OnUploadClicked;

            CancelAndDisposeCts();
            DismissDialog();
        }

        // ═════════════════════════════════════════════════════════════════
        //  Export flow
        // ═════════════════════════════════════════════════════════════════

        private void OnExportClicked()
        {
            if (viewModel.IsRunning) return;

            ShowDialog(ExportDialogFactory.CreateExportConfirmation(
                onConfirm: () => _ = RunExportAsync(),
                onCancel: DismissDialog));
        }

        private async Task RunExportAsync()
        {
            viewModel.Reset();
            CancelAndDisposeCts();
            cts = new CancellationTokenSource();

            // Show progress dialog
            var progressContent = new ProgressContent();
            ShowDialog(ExportDialogFactory.CreateProgressDialog(
                progressContent, OnCancelClicked));

            try
            {
                // Open folder dialog (runs on main thread)
                string targetDir = await CustomDialogBox.OpenSaveFolderDialogAsync();
                if (string.IsNullOrEmpty(targetDir))
                {
                    viewModel.Reset();
                    DismissDialog();
                    return;
                }

                var progress = CreateProgressHandler(progressContent);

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
            finally
            {
                SetButtonsEnabled(true);
            }
        }

        // ═════════════════════════════════════════════════════════════════
        //  Upload flow
        // ═════════════════════════════════════════════════════════════════

        private void OnUploadClicked()
        {
            if (viewModel.IsRunning) return;

            IUploadProvider provider = selectedProviderAccessor?.Invoke();
            if (provider == null || !provider.IsReady)
            {
                Debug.LogWarning("No upload provider selected or provider not ready.");
                return;
            }

            ShowDialog(ExportDialogFactory.CreateUploadConfirmation(
                onConfirm: () => _ = RunUploadAsync(provider),
                onCancel: DismissDialog));
        }

        private async Task RunUploadAsync(IUploadProvider provider)
        {
            viewModel.Reset();
            CancelAndDisposeCts();
            cts = new CancellationTokenSource();

            // Show progress dialog
            var progressContent = new ProgressContent();
            ShowDialog(ExportDialogFactory.CreateProgressDialog(
                progressContent, OnCancelClicked));

            SetButtonsEnabled(false);

            try
            {
                var progress = CreateProgressHandler(progressContent);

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
            finally
            {
                SetButtonsEnabled(true);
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

        private Progress<ExportProgress> CreateProgressHandler(ProgressContent progressContent)
        {
            return new Progress<ExportProgress>(p =>
            {
                viewModel.SetProgress(p);

                string statusText = ResolveStatusMessage(p.StatusMessageKey);
                progressContent.UpdateProgress(p.Percent, statusText);
            });
        }

        /// <summary>
        /// Resolves a string table key from the "Export" table to localized text.
        /// Falls back to the key itself if resolution fails.
        /// </summary>
        private static string ResolveStatusMessage(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;

            try
            {
                var table = UnityEngine.Localization.Settings.LocalizationSettings
                    .StringDatabase?.GetTable("Export");
                var entry = table?.GetEntry(key);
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

        // ═════════════════════════════════════════════════════════════════
        //  UI helpers
        // ═════════════════════════════════════════════════════════════════

        private void SetButtonsEnabled(bool enabled)
        {
            exportButton?.SetEnabled(enabled);
            uploadButton?.SetEnabled(enabled);
        }
    }
}
