#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using VR_Koni.Features.DataTransfer.Data.Export;

namespace VR_Koni.Tests.DataTransfer
{
    /// <summary>
    /// In-memory mock for IExcelExportService.
    /// 
    /// Configure behavior before each test:
    ///   mock.ResultToReturn = ExportResult.Ok("/path/to/file.xlsx");
    ///   mock.DelayMs = 100;  // simulate async work
    ///   mock.ShouldThrow = new InvalidOperationException("boom");
    /// 
    /// Assert after the test:
    ///   Assert.AreEqual("/expected/dir", mock.LastTargetDirectory);
    ///   Assert.AreEqual(3, mock.ProgressReports.Count);
    /// </summary>
    public class MockExcelExportService : IExcelExportService
    {
        // ─── Configuration ──────────────────────────────────────────────

        /// <summary>Result to return from ExportAsync. Default: Ok.</summary>
        public ExportResult ResultToReturn { get; set; } =
            ExportResult.Ok("/mock/export.xlsx");

        /// <summary>If set, ExportAsync throws this instead of returning.</summary>
        public Exception ShouldThrow { get; set; }

        /// <summary>Simulated delay in milliseconds. 0 = immediate.</summary>
        public int DelayMs { get; set; }

        /// <summary>
        /// If true, the mock reports progress at 0%, 50%, 100%.
        /// Useful for testing that the presenter handles progress callbacks.
        /// </summary>
        public bool ReportProgress { get; set; } = true;

        // ─── Captured state ─────────────────────────────────────────────

        /// <summary>Number of times ExportAsync was called.</summary>
        public int CallCount { get; private set; }

        /// <summary>Last targetDirectory passed to ExportAsync.</summary>
        public string LastTargetDirectory { get; private set; }

        /// <summary>Last CancellationToken passed to ExportAsync.</summary>
        public CancellationToken LastCancellationToken { get; private set; }

        /// <summary>All ExportProgress reports that were sent.</summary>
        public List<ExportProgress> ProgressReports { get; } = new();

        // ─── Implementation ─────────────────────────────────────────────

        public async Task<ExportResult> ExportAsync(
            string targetDirectory,
            string fileName = null,
            IProgress<ExportProgress> progress = null,
            CancellationToken ct = default)
        {
            CallCount++;
            LastTargetDirectory = targetDirectory;
            LastCancellationToken = ct;
            ProgressReports.Clear();

            if (ShouldThrow != null)
                throw ShouldThrow;

            ct.ThrowIfCancellationRequested();

            if (ReportProgress)
            {
                ReportAndCapture(progress, new ExportProgress(
                    ExportPhase.Exporting, 0f, "PhaseExporting"));
            }

            if (DelayMs > 0)
                await Task.Delay(DelayMs, ct);

            ct.ThrowIfCancellationRequested();

            if (!ReportProgress) return ResultToReturn;
            ReportAndCapture(progress, new ExportProgress(
                                                          ExportPhase.Exporting, 50f, "PhaseExporting"));

            ReportAndCapture(progress, new ExportProgress(
                                                          ExportPhase.Exporting, 100f, "PhaseExporting"));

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
            LastTargetDirectory = null;
            LastCancellationToken = CancellationToken.None;
            ProgressReports.Clear();
        }
    }
}
#endif
