using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.Features.DataTransfer.Data.Export;
using VR_Koni.Features.DataTransfer.Data.Upload;

namespace VR_Koni.Features.DataTransfer
{
    /// <summary>
    /// Orchestrates the complete export/upload flow:
    ///   Button click → Confirmation dialog → Progress dialog → Result dialog
    /// 
    /// Owns workflow decisions and the CancellationTokenSource.
    /// Delegates dialog lifecycle and progress UI updates to ExportDialogController.
    /// Delegates actual work to IExcelExportService and IUploadOrchestrator.
    /// 
    /// Dependencies are provided by the active VContainer scope.
    /// </summary>
    // ReSharper disable once ClassNeverInstantiated.Global
    // VContainer instantiates this presenter from ConsultationRoomScope; constructing it manually would bypass scoped dependencies.
    public class ExportPresenter : IDisposable
    {
        private readonly IExcelExportService exportService;
        private readonly IUploadOrchestrator uploadOrchestrator;
        private readonly ExportState state;
        private readonly IFolderPicker folderPicker;
        private readonly ExportDialogController dialogController = new();
        private IUploadProvider currentProvider;

        private CancellationTokenSource cts;

        // Button references — wired via Setup()
        private Button exportButton;
        private Button uploadButton;

        protected ExportPresenter(
            IExcelExportService exportService,
            IUploadOrchestrator uploadOrchestrator,
            ExportState state,
            IFolderPicker folderPicker)
        {
            this.exportService = exportService;
            this.uploadOrchestrator = uploadOrchestrator;
            this.state = state;
            this.folderPicker = folderPicker;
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
        /// The parameterDialogLayer is the overlay container where Dialogs are added.
        /// Typically, the root of the UIDocument.
        /// </summary>
        public void Setup(VisualElement adminRoot, VisualElement parameterDialogLayer)
        {
            dialogController.Attach(parameterDialogLayer);

            exportButton = adminRoot.Q<Button>("ExportStatisticsButton");
            uploadButton = adminRoot.Q<Button>("UploadButton");

            if (exportButton != null)
                exportButton.clicked += OnExportClicked;

            if (uploadButton != null)
                uploadButton.clicked += OnUploadClicked;

            UpdateUploadButtonState();
        }

        /// <summary>
        /// Releases UI event subscriptions, provider readiness subscriptions, any active cancellation token,
        /// and the currently visible dialog.
        /// </summary>
        public void Dispose()
        {
            if (exportButton != null)
                exportButton.clicked -= OnExportClicked;

            if (uploadButton != null)
                uploadButton.clicked -= OnUploadClicked;

            if (currentProvider != null)
                currentProvider.OnReadyStateChanged -= OnProviderReadyChanged;

            CancelAndDisposeCts();
            dialogController.Dismiss();
        }

        // ═════════════════════════════════════════════════════════════════
        //  UX
        // ═════════════════════════════════════════════════════════════════
        /// <summary>
        /// Replaces the active upload transport and keeps upload-button readiness in sync with provider state.
        /// UI controller binding/unbinding is owned by the view, not by this presenter.
        /// </summary>
        public void OnProviderChanged(IUploadProvider provider)
        {
            // Unsubscribe from old provider
            if (currentProvider != null)
            {
                currentProvider.OnReadyStateChanged -= OnProviderReadyChanged;
            }

            currentProvider = provider;

            // Subscribe to new provider
            if (currentProvider != null)
                currentProvider.OnReadyStateChanged += OnProviderReadyChanged;

            UpdateUploadButtonState();
        }

        private void OnProviderReadyChanged(bool isReady)
        {
            UpdateUploadButtonState();
        }

        private void UpdateUploadButtonState()
        {
            bool enabled = !state.IsRunning && currentProvider is { IsReady: true };

            uploadButton?.SetEnabled(enabled);
        }
        // ═════════════════════════════════════════════════════════════════
        //  Export flow
        // ═════════════════════════════════════════════════════════════════

        private void OnExportClicked()
        {
            if (state.IsRunning) return;

            dialogController.ShowExportConfirmation(
                onConfirm: () => _ = RunExportAsync(),
                onCancel: dialogController.Dismiss);
        }

        private async Task RunExportAsync()
        {
            state.Reset();
            CancelAndDisposeCts();
            cts = new CancellationTokenSource();

            dialogController.ShowProgress(OnCancelClicked);
            SetButtonsEnabled(false);

            try
            {
                // Open file dialog (runs on main thread)
                string fullPath = await folderPicker.OpenSaveFolderDialogAsync();
                if (string.IsNullOrEmpty(fullPath))
                {
                    state.Reset();
                    dialogController.Dismiss();
                    return;
                }

                string targetDir = Path.GetDirectoryName(fullPath);
                string fileName = Path.GetFileName(fullPath);

                Progress<ExportProgress> progress = CreateProgressHandler();

                ExportResult result = await exportService.ExportAsync(
                                                                      targetDir, fileName, progress, cts.Token);

                HandleExportResult(result);
            }
            catch (OperationCanceledException)
            {
                HandleExportResult(ExportResult.Cancel());
            }
            catch (Exception ex)
            {
                Debug.LogError($"Export error: {ex}");
                HandleExportResult(ExportResult.Fail(ex.Message));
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
            if (state.IsRunning) return;

            if (currentProvider is not { IsReady: true })
            {
                Debug.LogWarning("No upload provider selected or provider not ready.");
                return;
            }

            dialogController.ShowUploadConfirmation(
                onConfirm: () => _ = RunUploadAsync(currentProvider),
                onCancel: dialogController.Dismiss);
        }

        private async Task RunUploadAsync(IUploadProvider provider)
        {
            state.Reset();
            CancelAndDisposeCts();
            cts = new CancellationTokenSource();

            dialogController.ShowProgress(OnCancelClicked);
            SetButtonsEnabled(false);

            try
            {
                Progress<ExportProgress> progress = CreateProgressHandler();

                ExportResult result = await uploadOrchestrator.UploadAsync(
                                                                           provider, progress, cts.Token);

                HandleUploadResult(result);
            }
            catch (OperationCanceledException)
            {
                HandleUploadResult(ExportResult.Cancel());
            }
            catch (Exception ex)
            {
                Debug.LogError($"Upload error: {ex}");
                HandleUploadResult(ExportResult.Fail(ex.Message));
            }
            finally
            {
                SetButtonsEnabled(true);
            }
        }

        // ═════════════════════════════════════════════════════════════════
        //  Result handling
        // ═════════════════════════════════════════════════════════════════

        private void HandleExportResult(ExportResult result)
        {
            ApplyResultToState(result);
            dialogController.ShowExportResult(result, dialogController.Dismiss);
        }

        private void HandleUploadResult(ExportResult result)
        {
            ApplyResultToState(result);
            dialogController.ShowUploadResult(result, dialogController.Dismiss);
        }

        private void ApplyResultToState(ExportResult result)
        {
            if (result.Success)
            {
                state.SetSuccess(result.FilePath);
            }
            else if (result.IsCancelled)
            {
                state.SetCancelled();
            }
            else
            {
                state.SetFailed(result.ErrorMessage);
            }
        }

        // ═════════════════════════════════════════════════════════════════
        //  Progress
        // ═════════════════════════════════════════════════════════════════

        private Progress<ExportProgress> CreateProgressHandler()
        {
            CancellationToken ct = cts.Token; // capture token
            return new Progress<ExportProgress>(p =>
            {
                if (ct.IsCancellationRequested) return; // filter late reports
                state.SetProgress(p);
                dialogController.UpdateProgress(p);
            });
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
            if (cts == null) return;
            if (!cts.IsCancellationRequested)
                cts.Cancel();
            cts.Dispose();
            cts = null;
        }

        // ═════════════════════════════════════════════════════════════════
        //  UI helpers
        // ═════════════════════════════════════════════════════════════════

        private void SetButtonsEnabled(bool enabled)
        {
            exportButton?.SetEnabled(enabled);
            UpdateUploadButtonState();
        }
    }
}
