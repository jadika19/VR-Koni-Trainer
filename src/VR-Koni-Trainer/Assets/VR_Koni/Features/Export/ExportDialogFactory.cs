using System;
using UnityEngine.Localization;
using VR_Koni.UI.Common.Scripts.Components.Dialog;
using VR_Koni.UI.Components.Dialog;

namespace VR_Koni.Features.Export
{
    /// <summary>
    /// Creates Dialog instances for the export/upload flow.
    /// 
    /// All dialogs are created, shown, and removed by the ExportPresenter.
    /// The factory itself is stateless.
    /// </summary>
    public static class ExportDialogFactory
    {
        private const string TABLE = "Export";

        // ─── Export flow ────────────────────────────────────────────────

        /// <summary>
        /// "Do you want to export?" confirmation dialog.
        /// Primary = "Export", Secondary = "Cancel".
        /// </summary>
        public static Dialog CreateExportConfirmation(Action onConfirm, Action onCancel)
        {
            return new DialogBuilder()
                .WithHeader("ExportConfirmHeader", TABLE)
                .WithDescription("ExportConfirmDescription", TABLE)
                .WithPrimaryButton(L("ExportConfirmButton"))
                .WithSecondaryButton()
                .OnClose(confirmed =>
                {
                    if (confirmed) onConfirm?.Invoke();
                    else onCancel?.Invoke();
                })
                .Build();
        }

        /// <summary>
        /// "Export successful" result dialog. Single "OK" button.
        /// </summary>
        public static Dialog CreateExportSuccess(Action onDismiss)
        {
            return new DialogBuilder()
                .WithHeader("ExportSuccessHeader", TABLE)
                .WithDescription("ExportSuccessBody", TABLE)
                .WithPrimaryButton()
                .OnClose(_ => onDismiss?.Invoke())
                .Build();
        }

        /// <summary>
        /// "Export cancelled" result dialog. Single "OK" button.
        /// </summary>
        public static Dialog CreateExportCancelled(Action onDismiss)
        {
            return new DialogBuilder()
                .WithHeader("ExportCancelledHeader", TABLE)
                .WithDescription("ExportCancelledBody", TABLE)
                .WithPrimaryButton()
                .OnClose(_ => onDismiss?.Invoke())
                .Build();
        }

        /// <summary>
        /// "Export failed" result dialog. Single "OK" button.
        /// Error message is shown in the description via Smart String {0}.
        /// </summary>
        public static Dialog CreateExportFailed(string errorMessage, Action onDismiss)
        {
            LocalizedString description = L("ExportFailedBody");
            description.Arguments = new object[] { errorMessage ?? "Unknown error" };

            return new DialogBuilder()
                .WithHeader("ExportFailedHeader", TABLE)
                .WithDescription(description)
                .WithPrimaryButton()
                .AsError()
                .OnClose(_ => onDismiss?.Invoke())
                .Build();
        }

        // ─── Upload flow ────────────────────────────────────────────────

        /// <summary>
        /// "Do you want to upload?" confirmation dialog.
        /// Primary = "Upload", Secondary = "Cancel".
        /// </summary>
        public static Dialog CreateUploadConfirmation(Action onConfirm, Action onCancel)
        {
            return new DialogBuilder()
                .WithHeader("UploadConfirmHeader", TABLE)
                .WithDescription("UploadConfirmDescription", TABLE)
                .WithPrimaryButton("UploadConfirmButton", TABLE)
                .WithSecondaryButton()
                .OnClose(confirmed =>
                {
                    if (confirmed) onConfirm?.Invoke();
                    else onCancel?.Invoke();
                })
                .Build();
        }

        /// <summary>
        /// "Upload successful" result dialog. Single "OK" button.
        /// </summary>
        public static Dialog CreateUploadSuccess(Action onDismiss)
        {
            return new DialogBuilder()
                .WithHeader("UploadSuccessHeader", TABLE)
                .WithDescription("UploadSuccessBody", TABLE)
                .WithPrimaryButton()
                .OnClose(_ => onDismiss?.Invoke())
                .Build();
        }

        /// <summary>
        /// "Upload cancelled" result dialog. Single "OK" button.
        /// </summary>
        public static Dialog CreateUploadCancelled(Action onDismiss)
        {
            return new DialogBuilder()
                .WithHeader("UploadCancelledHeader", TABLE)
                .WithDescription("UploadCancelledBody", TABLE)
                .WithPrimaryButton()
                .OnClose(_ => onDismiss?.Invoke())
                .Build();
        }

        /// <summary>
        /// "Upload failed" result dialog. Single "OK" button.
        /// </summary>
        public static Dialog CreateUploadFailed(string errorMessage, Action onDismiss)
        {
            LocalizedString description = L("UploadFailedBody");
            description.Arguments = new object[] { errorMessage ?? "Unknown error" };

            return new DialogBuilder()
                .WithHeader("UploadFailedHeader", TABLE)
                .WithDescription(description)
                .WithPrimaryButton()
                .AsError()
                .OnClose(_ => onDismiss?.Invoke())
                .Build();
        }

        // ─── Shared: Progress dialog ────────────────────────────────────

        /// <summary>
        /// Progress dialog with ProgressContent and a Cancel button.
        /// Used by both export and upload flows.
        /// 
        /// The caller owns the ProgressContent instance and updates it
        /// via progressContent.UpdateProgress() as the operation runs.
        /// </summary>
        public static Dialog CreateProgressDialog(
            ProgressContent progressContent,
            Action onCancel)
        {
            return new DialogBuilder()
                .WithHeader("ProcessingHeader", TABLE)
                .WithDescription("ProcessingDescription", TABLE)
                .WithContent(progressContent)
                .WithPrimaryButton("Cancel", "Common")
                .OnClose(_ => onCancel?.Invoke())
                .Build();
        }

        private static LocalizedString L(string key)
        {
            return new LocalizedString { TableReference = TABLE, TableEntryReference = key };
            
        }
    }
}
