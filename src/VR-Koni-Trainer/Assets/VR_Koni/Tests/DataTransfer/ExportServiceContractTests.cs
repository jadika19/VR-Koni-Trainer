#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Threading;
using NUnit.Framework;
using VR_Koni.DataTransfer.Tests;
using VR_Koni.Features.DataTransfer.Data.Export;

namespace VR_Koni.Tests.DataTransfer
{
    /// <summary>
    /// Tests the mock services to verify they honor the contract
    /// that ExportFlowController depends on. Also serves as documentation
    /// for how the services behave in different scenarios.
    /// 
    /// All tests are synchronous (GetAwaiter().GetResult()) because
    /// Unity's NUnit 3.5 does not reliably support async Task test methods.
    /// </summary>
    [TestFixture]
    public class ExcelExportServiceContractTests
    {
        private MockExcelExportService mock;

        [SetUp]
        public void SetUp()
        {
            mock = new MockExcelExportService();
        }

        // ─── Success path ───────────────────────────────────────────────

        [Test]
        public void ExportAsync_Success_ReturnsOkResult()
        {
            mock.ResultToReturn = ExportResult.Ok("/tmp/export.xlsx");

            ExportResult result = mock.ExportAsync("/tmp").GetAwaiter().GetResult();

            Assert.IsTrue(result.Success);
            Assert.AreEqual("/tmp/export.xlsx", result.FilePath);
        }

        [Test]
        public void ExportAsync_CapturesTargetDirectory()
        {
            mock.ExportAsync("/my/dir").GetAwaiter().GetResult();

            Assert.AreEqual("/my/dir", mock.LastTargetDirectory);
            Assert.AreEqual(1, mock.CallCount);
        }

        [Test]
        public void ExportAsync_ReportsProgress()
        {
            mock.ReportProgress = true;
            var received = new List<ExportProgress>();
            var progress = new Progress<ExportProgress>(p => received.Add(p));

            mock.ExportAsync("/tmp", progress: progress).GetAwaiter().GetResult();

            // Mock reports at 0%, 50%, 100%
            Assert.AreEqual(3, mock.ProgressReports.Count);
            Assert.AreEqual(0f, mock.ProgressReports[0].Percent);
            Assert.AreEqual(50f, mock.ProgressReports[1].Percent);
            Assert.AreEqual(100f, mock.ProgressReports[2].Percent);
        }

        // ─── Failure path ───────────────────────────────────────────────

        [Test]
        public void ExportAsync_Failure_ReturnsFailResult()
        {
            mock.ResultToReturn = ExportResult.Fail("disk full");

            ExportResult result = mock.ExportAsync("/tmp").GetAwaiter().GetResult();

            Assert.IsFalse(result.Success);
            Assert.AreEqual("disk full", result.ErrorMessage);
            Assert.IsFalse(result.IsCancelled);
        }

        [Test]
        public void ExportAsync_ThrowsConfiguredException()
        {
            mock.ShouldThrow = new InvalidOperationException("no data");

            Assert.Throws<InvalidOperationException>(() =>
                mock.ExportAsync("/tmp").GetAwaiter().GetResult());
        }

        // ─── Cancellation path ──────────────────────────────────────────

        [Test]
        public void ExportAsync_Cancelled_ReturnsCancelResult()
        {
            mock.ResultToReturn = ExportResult.Cancel();

            ExportResult result = mock.ExportAsync("/tmp").GetAwaiter().GetResult();

            Assert.IsFalse(result.Success);
            Assert.IsTrue(result.IsCancelled);
        }

        [Test]
        public void ExportAsync_ThrowsOnCancelledToken()
        {
            var cts = new CancellationTokenSource();
            cts.Cancel();

            Assert.Throws<OperationCanceledException>(() =>
                mock.ExportAsync("/tmp", ct: cts.Token).GetAwaiter().GetResult());
        }

        [Test]
        public void ExportAsync_CapturesCancellationToken()
        {
            var cts = new CancellationTokenSource();

            mock.ExportAsync("/tmp", ct: cts.Token).GetAwaiter().GetResult();

            Assert.IsTrue(mock.LastCancellationToken.CanBeCanceled);
        }
    }

    [TestFixture]
    public class UploadOrchestratorContractTests
    {
        private MockUploadOrchestrator mock;

        [SetUp]
        public void SetUp()
        {
            mock = new MockUploadOrchestrator();
        }

        [Test]
        public void UploadAsync_Success_ReturnsOkResult()
        {
            mock.ResultToReturn = ExportResult.Ok("/tmp/upload.zip");

            ExportResult result = mock.UploadAsync(null).GetAwaiter().GetResult();

            Assert.IsTrue(result.Success);
            Assert.AreEqual("/tmp/upload.zip", result.FilePath);
        }

        [Test]
        public void UploadAsync_ReportsProgressAcrossFourPhases()
        {
            mock.ReportProgress = true;

            mock.UploadAsync(null).GetAwaiter().GetResult();

            Assert.AreEqual(4, mock.ProgressReports.Count);
            Assert.AreEqual(ExportPhase.Exporting, mock.ProgressReports[0].Phase);
            Assert.AreEqual(ExportPhase.Preparing, mock.ProgressReports[1].Phase);
            Assert.AreEqual(ExportPhase.Zipping, mock.ProgressReports[2].Phase);
            Assert.AreEqual(ExportPhase.Uploading, mock.ProgressReports[3].Phase);
        }

        [Test]
        public void UploadAsync_Failure_ReturnsFailResult()
        {
            mock.ResultToReturn = ExportResult.Fail("connection refused");

            ExportResult result = mock.UploadAsync(null).GetAwaiter().GetResult();

            Assert.IsFalse(result.Success);
            Assert.AreEqual("connection refused", result.ErrorMessage);
        }

        [Test]
        public void UploadAsync_ThrowsConfiguredException()
        {
            mock.ShouldThrow = new TimeoutException("timeout");

            Assert.Throws<TimeoutException>(() =>
                mock.UploadAsync(null).GetAwaiter().GetResult());
        }

        [Test]
        public void UploadAsync_ThrowsOnCancelledToken()
        {
            var cts = new CancellationTokenSource();
            cts.Cancel();

            Assert.Throws<OperationCanceledException>(() =>
                mock.UploadAsync(null, ct: cts.Token).GetAwaiter().GetResult());
        }

        [Test]
        public void UploadAsync_CapturesProvider()
        {
            mock.UploadAsync(null).GetAwaiter().GetResult();

            Assert.AreEqual(1, mock.CallCount);
            Assert.IsNull(mock.LastProvider);
        }
    }
}
#endif
