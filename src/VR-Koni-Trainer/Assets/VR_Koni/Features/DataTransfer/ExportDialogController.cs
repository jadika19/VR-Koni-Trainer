using System;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;
using VR_Koni.Features.DataTransfer.Data.Export;
using VR_Koni.UI.Common.Scripts.Components.Dialog;
using VR_Koni.UI.Components.Dialog;

namespace VR_Koni.Features.DataTransfer
{
    /// <summary>
    /// Owns the lifecycle of export and upload dialogs.
    /// It creates dialogs through <see cref="ExportDialogFactory"/>, attaches them to the configured UI layer,
    /// updates progress content, and resolves localized status/error messages for display.
    /// </summary>
    public class ExportDialogController
    {
        private VisualElement dialogLayer;
        private Dialog currentDialog;
        private ProgressContent currentProgressContent;

        /// <summary>
        /// Sets the UI Toolkit layer where transient export/upload dialogs are displayed.
        /// </summary>
        public void Attach(VisualElement dialogLayer)
        {
            this.dialogLayer = dialogLayer;
        }

        public void ShowExportConfirmation(Action onConfirm, Action onCancel)
        {
            ShowDialog(ExportDialogFactory.CreateExportConfirmation(onConfirm, onCancel));
        }

        public void ShowUploadConfirmation(Action onConfirm, Action onCancel)
        {
            ShowDialog(ExportDialogFactory.CreateUploadConfirmation(onConfirm, onCancel));
        }

        public void ShowProgress(Action onCancel)
        {
            ProgressContent progressContent = new ProgressContent();
            ShowDialog(ExportDialogFactory.CreateProgressDialog(progressContent, onCancel));
            currentProgressContent = progressContent;
        }

        /// <summary>
        /// Updates the currently visible progress dialog using a progress report from the active export/upload workflow.
        /// If no progress dialog is visible, the report is ignored.
        /// </summary>
        public void UpdateProgress(ExportProgress progress)
        {
            if (currentProgressContent == null)
            {
                return;
            }

            string statusText = ResolveStatusMessage(progress.StatusMessageKey);
            currentProgressContent.UpdateProgress(progress.Percent, statusText);
        }

        /// <summary>
        /// Shows the correct terminal dialog for an export operation based on success, cancellation, or failure state.
        /// </summary>
        public void ShowExportResult(ExportResult result, Action onDismiss)
        {
            if (result.Success)
            {
                ShowDialog(ExportDialogFactory.CreateExportSuccess(onDismiss));
                return;
            }

            if (result.IsCancelled)
            {
                ShowDialog(ExportDialogFactory.CreateExportCancelled(onDismiss));
                return;
            }

            ShowDialog(ExportDialogFactory.CreateExportFailed(result.ErrorMessage, onDismiss));
        }

        /// <summary>
        /// Shows the correct terminal dialog for an upload operation and resolves typed transfer errors to display text.
        /// </summary>
        public void ShowUploadResult(ExportResult result, Action onDismiss)
        {
            if (result.Success)
            {
                ShowDialog(ExportDialogFactory.CreateUploadSuccess(onDismiss));
                return;
            }

            if (result.IsCancelled)
            {
                ShowDialog(ExportDialogFactory.CreateUploadCancelled(onDismiss));
                return;
            }

            ShowDialog(ExportDialogFactory.CreateUploadFailed(ResolveErrorMessage(result), onDismiss));
        }

        /// <summary>
        /// Removes the current dialog and clears any progress content reference.
        /// </summary>
        public void Dismiss()
        {
            currentDialog?.RemoveFromHierarchy();
            currentDialog = null;
            currentProgressContent = null;
        }

        private void ShowDialog(Dialog dialog)
        {
            Dismiss();
            currentDialog = dialog;
            dialogLayer?.Add(currentDialog);
        }

        /// <summary>
        /// Resolves a string table key from the "Export" table to localized text.
        /// Falls back to the key itself if resolution fails.
        /// </summary>
        private static string ResolveStatusMessage(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            try
            {
                StringTable table = LocalizationSettings.StringDatabase?.GetTable("Export");
                StringTableEntry entry = table?.GetEntry(key);
                return entry?.GetLocalizedString() ?? key;
            }
            catch
            {
                return key;
            }
        }

        private static string ResolveErrorMessage(ExportResult result)
        {
            if (result == null)
            {
                return string.Empty;
            }

            if (string.IsNullOrEmpty(result.ErrorMessageKey))
            {
                return result.ErrorMessage;
            }

            string message = ResolveStatusMessage(result.ErrorMessageKey);
            return string.IsNullOrEmpty(result.ErrorDetailMessage)
                ? message
                : $"{message}: {result.ErrorDetailMessage}";
        }
    }
}
