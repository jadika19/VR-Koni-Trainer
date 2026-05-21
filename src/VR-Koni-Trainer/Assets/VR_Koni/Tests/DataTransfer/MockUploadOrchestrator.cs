#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using VR_Koni.Features.DataTransfer.Data.Export;
using VR_Koni.Features.DataTransfer.Data.Upload;

namespace VR_Koni.Tests.DataTransfer
{
    /// <summary>
    /// In-memory mock for IUploadOrchestrator.
    /// 
    /// Configure behavior before each test:
    ///   mock.ResultToReturn = ExportResult.Ok("/path/to/upload.zip");
    ///   mock.DelayMs = 50;
    ///   mock.ShouldThrow = new TimeoutException("connection lost");
    /// 
    /// Assert after the test:
    ///   Assert.IsNotNull(mock.LastProvider);
    ///   Assert.IsTrue(mock.LastCancellationToken.CanBeCanceled);
    /// </summary>
    public class MockUploadOrchestrator : IUploadOrchestrator
    {
        // ─── Configuration ──────────────────────────────────────────────

        /// <summary>Result to return from UploadAsync. Default: Ok.</summary>
        public ExportResult ResultToReturn { get; set; } =
            ExportResult.Ok("/mock/upload.zip");

        /// <summary>If set, UploadAsync throws this instead of returning.</summary>
        public Exception ShouldThrow { get; set; }

        /// <summary>Simulated delay in milliseconds. 0 = immediate.</summary>
        public int DelayMs { get; set; }

        /// <summary>
        /// If true, the mock reports progress at 0%, 25%, 50%, 100%.
        /// Mirrors the four upload pipeline steps.
        /// </summary>
        public bool ReportProgress { get; set; } = true;

        // ─── Captured state ─────────────────────────────────────────────

        /// <summary>Number of times UploadAsync was called.</summary>
        public int CallCount { get; private set; }

        /// <summary>Last provider passed to UploadAsync.</summary>
        public IUploadProvider LastProvider { get; private set; }

        /// <summary>Last CancellationToken passed to UploadAsync.</summary>
        public CancellationToken LastCancellationToken { get; private set; }

        /// <summary>All ExportProgress reports that were sent.</summary>
        public List<ExportProgress> ProgressReports { get; } = new();

        // ─── Implementation ─────────────────────────────────────────────

        public async Task<ExportResult> UploadAsync(
            IUploadProvider provider,
            IProgress<ExportProgress> progress = null,
            CancellationToken ct = default)
        {
            CallCount++;
            LastProvider = provider;
            LastCancellationToken = ct;
            ProgressReports.Clear();

            if (ShouldThrow != null)
                throw ShouldThrow;

            ct.ThrowIfCancellationRequested();

            if (ReportProgress)
            {
                ReportAndCapture(progress, new ExportProgress(
                    ExportPhase.Exporting, 0f, "PhaseExporting"));

                ReportAndCapture(progress, new ExportProgress(
                    ExportPhase.Preparing, 25f, "PhasePreparing"));
            }

            if (DelayMs > 0)
                await Task.Delay(DelayMs, ct);

            ct.ThrowIfCancellationRequested();

            if (!ReportProgress) return ResultToReturn;
            ReportAndCapture(progress, new ExportProgress(
                                                          ExportPhase.Zipping, 50f, "PhaseZipping"));

            ReportAndCapture(progress, new ExportProgress(
                                                          ExportPhase.Uploading, 100f, "PhaseUploading"));

            return ResultToReturn;
        }

        private void ReportAndCapture(IProgress<ExportProgress> progress, ExportProgress report)
        {
            ProgressReports.Add(report);
            progress?.Report(report);
        }

        // ─── Test helpers ───────────────────────────────────────────────

        /// <summary>Resets all captured state. Does not reset configuration.</summary>
        public void ResetCaptures()
        {
            CallCount = 0;
            LastProvider = null;
            LastCancellationToken = CancellationToken.None;
            ProgressReports.Clear();
        }
    }
}
#endif
