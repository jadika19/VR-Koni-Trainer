using System;
using Unity.Properties;
using UnityEngine.UIElements;
using VR_Koni.Features.Export.Data;

namespace VR_Koni.Features.Export
{
    /// <summary>
    /// Observable state for the entire export/upload flow.
    /// 
    /// The ExportPresenter updates this ViewModel as operations progress.
    /// Although the current Dialog-based UI doesn't use UXML data binding
    /// (dialogs are ephemeral), the ViewModel serves two purposes:
    /// 
    /// 1. Single source of truth for flow state — the Presenter reads
    ///    Phase/IsRunning to guard against double-clicks, concurrent operations, etc.
    /// 2. Ready for future persistent UI elements (e.g. a status bar showing
    ///    last export result) that could bind to these properties via UXML.
    /// 
    /// Implements INotifyBindablePropertyChanged so properties work with
    /// UI Toolkit data binding if needed later.
    /// </summary>
    [GeneratePropertyBag]
    public partial class ExportViewModel : INotifyBindablePropertyChanged
    {
        public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;

        // ─── Observable properties ──────────────────────────────────────

        private ExportPhase phase = ExportPhase.Idle;

        [CreateProperty]
        public ExportPhase Phase
        {
            get => phase;
            private set
            {
                if (phase == value) return;
                phase = value;
                Notify(nameof(Phase));
                Notify(nameof(IsRunning));
                Notify(nameof(IsComplete));
            }
        }

        private float progressPercent;

        [CreateProperty]
        public float ProgressPercent
        {
            get => progressPercent;
            private set
            {
                if (Math.Abs(progressPercent - value) < 0.01f) return;
                progressPercent = value;
                Notify(nameof(ProgressPercent));
            }
        }

        private string statusMessageKey;

        [CreateProperty]
        public string StatusMessageKey
        {
            get => statusMessageKey;
            private set
            {
                if (statusMessageKey == value) return;
                statusMessageKey = value;
                Notify(nameof(StatusMessageKey));
            }
        }

        private string errorMessage;

        [CreateProperty]
        public string ErrorMessage
        {
            get => errorMessage;
            private set
            {
                if (errorMessage == value) return;
                errorMessage = value;
                Notify(nameof(ErrorMessage));
            }
        }

        private string resultFilePath;

        [CreateProperty]
        public string ResultFilePath
        {
            get => resultFilePath;
            private set
            {
                if (resultFilePath == value) return;
                resultFilePath = value;
                Notify(nameof(ResultFilePath));
            }
        }

        // ─── Computed properties ────────────────────────────────────────

        [CreateProperty]
        public bool IsRunning => Phase is ExportPhase.Exporting
            or ExportPhase.Preparing
            or ExportPhase.Zipping
            or ExportPhase.Uploading;

        [CreateProperty]
        public bool IsComplete => Phase is ExportPhase.Success
            or ExportPhase.Failed
            or ExportPhase.Cancelled;

        // ─── State transitions ──────────────────────────────────────────

        /// <summary>
        /// Updates state from an ExportProgress report.
        /// Called by the Presenter's IProgress callback.
        /// </summary>
        public void SetProgress(ExportProgress progress)
        {
            if(IsComplete) return;  // sometimes the last status update comes too late and would result in inconsistency
            Phase = progress.Phase;
            ProgressPercent = progress.Percent;
            StatusMessageKey = progress.StatusMessageKey;
        }

        /// <summary>
        /// Marks the operation as successfully completed.
        /// </summary>
        public void SetSuccess(string filePath)
        {
            Phase = ExportPhase.Success;
            ProgressPercent = 100f;
            ResultFilePath = filePath;
            ErrorMessage = null;
        }

        /// <summary>
        /// Marks the operation as failed with an error message.
        /// </summary>
        public void SetFailed(string error)
        {
            Phase = ExportPhase.Failed;
            ErrorMessage = error;
        }

        /// <summary>
        /// Marks the operation as cancelled by the user.
        /// </summary>
        public void SetCancelled()
        {
            Phase = ExportPhase.Cancelled;
            ErrorMessage = null;
        }

        /// <summary>
        /// Resets all state to Idle. Call before starting a new operation
        /// or when dismissing a result dialog.
        /// </summary>
        public void Reset()
        {
            Phase = ExportPhase.Idle;
            ProgressPercent = 0f;
            StatusMessageKey = null;
            ErrorMessage = null;
            ResultFilePath = null;
        }

        // ─── INotifyBindablePropertyChanged ─────────────────────────────

        private void Notify(string propertyName)
        {
            propertyChanged?.Invoke(this,
                new BindablePropertyChangedEventArgs(propertyName));
        }
    }
}
