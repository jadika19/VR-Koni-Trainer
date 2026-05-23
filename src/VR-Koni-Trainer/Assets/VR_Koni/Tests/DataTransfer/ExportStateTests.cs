#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using VR_Koni.Features.DataTransfer;
using VR_Koni.Features.DataTransfer.Data.Export;

namespace VR_Koni.Tests.DataTransfer
{
    [TestFixture]
    public class ExportStateTests
    {
        private ExportState vm;
        private List<string> changedProperties;

        [SetUp]
        public void SetUp()
        {
            vm = new ExportState();
            changedProperties = new List<string>();
            vm.propertyChanged += (_, args) => changedProperties.Add(args.propertyName);
        }

        // ═════════════════════════════════════════════════════════════════
        //  Initial state
        // ═════════════════════════════════════════════════════════════════

        [Test]
        public void InitialState_IsIdle()
        {
            Assert.AreEqual(ExportPhase.Idle, vm.Phase);
            Assert.AreEqual(0f, vm.ProgressPercent);
            Assert.IsNull(vm.StatusMessageKey);
            Assert.IsNull(vm.ErrorMessage);
            Assert.IsNull(vm.ResultFilePath);
            Assert.IsFalse(vm.IsRunning);
            Assert.IsFalse(vm.IsComplete);
        }

        // ═════════════════════════════════════════════════════════════════
        //  SetProgress
        // ═════════════════════════════════════════════════════════════════

        [Test]
        public void SetProgress_UpdatesPhasePercentAndKey()
        {
            vm.SetProgress(new ExportProgress(ExportPhase.Exporting, 45f, "PhaseExporting"));

            Assert.AreEqual(ExportPhase.Exporting, vm.Phase);
            Assert.AreEqual(45f, vm.ProgressPercent, 0.01f);
            Assert.AreEqual("PhaseExporting", vm.StatusMessageKey);
        }

        [Test]
        public void SetProgress_SetsIsRunning_ForExportingPhase()
        {
            vm.SetProgress(new ExportProgress(ExportPhase.Exporting, 10f, "PhaseExporting"));

            Assert.IsTrue(vm.IsRunning);
            Assert.IsFalse(vm.IsComplete);
        }

        [Test]
        public void SetProgress_SetsIsRunning_ForPreparingPhase()
        {
            vm.SetProgress(new ExportProgress(ExportPhase.Preparing, 22f, "PhasePreparing"));

            Assert.IsTrue(vm.IsRunning);
        }

        [Test]
        public void SetProgress_SetsIsRunning_ForZippingPhase()
        {
            vm.SetProgress(new ExportProgress(ExportPhase.Zipping, 40f, "PhaseZipping"));

            Assert.IsTrue(vm.IsRunning);
        }

        [Test]
        public void SetProgress_SetsIsRunning_ForUploadingPhase()
        {
            vm.SetProgress(new ExportProgress(ExportPhase.Uploading, 75f, "PhaseUploading"));

            Assert.IsTrue(vm.IsRunning);
        }

        [Test]
        public void SetProgress_FiresPropertyChanged()
        {
            vm.SetProgress(new ExportProgress(ExportPhase.Exporting, 30f, "PhaseExporting"));

            Assert.Contains("Phase", changedProperties);
            Assert.Contains("ProgressPercent", changedProperties);
            Assert.Contains("StatusMessageKey", changedProperties);
            Assert.Contains("IsRunning", changedProperties);
            Assert.Contains("IsComplete", changedProperties);
        }

        [Test]
        public void SetProgress_SamePhase_DoesNotFirePhaseChanged()
        {
            vm.SetProgress(new ExportProgress(ExportPhase.Exporting, 10f, "PhaseExporting"));
            changedProperties.Clear();

            vm.SetProgress(new ExportProgress(ExportPhase.Exporting, 50f, "PhaseExporting"));

            Assert.IsFalse(changedProperties.Contains("Phase"));
            Assert.IsTrue(changedProperties.Contains("ProgressPercent"));
        }

        [Test]
        public void SetProgress_SmallPercentDelta_DoesNotFirePercentChanged()
        {
            vm.SetProgress(new ExportProgress(ExportPhase.Exporting, 50f, "PhaseExporting"));
            changedProperties.Clear();

            // Delta = 0.005 < threshold 0.01
            vm.SetProgress(new ExportProgress(ExportPhase.Exporting, 50.005f, "PhaseExporting"));

            Assert.IsFalse(changedProperties.Contains("ProgressPercent"));
        }

        // ═════════════════════════════════════════════════════════════════
        //  SetSuccess
        // ═════════════════════════════════════════════════════════════════

        [Test]
        public void SetSuccess_SetsPhaseAndFilePath()
        {
            vm.SetSuccess("/path/to/export.xlsx");

            Assert.AreEqual(ExportPhase.Success, vm.Phase);
            Assert.AreEqual(100f, vm.ProgressPercent, 0.01f);
            Assert.AreEqual("/path/to/export.xlsx", vm.ResultFilePath);
            Assert.IsNull(vm.ErrorMessage);
        }

        [Test]
        public void SetSuccess_SetsIsComplete()
        {
            vm.SetSuccess("/path/to/export.xlsx");

            Assert.IsTrue(vm.IsComplete);
            Assert.IsFalse(vm.IsRunning);
        }

        [Test]
        public void SetSuccess_ClearsErrorMessage()
        {
            vm.SetFailed("some error");
            vm.SetSuccess("/path/to/export.xlsx");

            Assert.IsNull(vm.ErrorMessage);
        }

        // ═════════════════════════════════════════════════════════════════
        //  SetFailed
        // ═════════════════════════════════════════════════════════════════

        [Test]
        public void SetFailed_SetsPhaseAndError()
        {
            vm.SetFailed("disk full");

            Assert.AreEqual(ExportPhase.Failed, vm.Phase);
            Assert.AreEqual("disk full", vm.ErrorMessage);
        }

        [Test]
        public void SetFailed_SetsIsComplete()
        {
            vm.SetFailed("error");

            Assert.IsTrue(vm.IsComplete);
            Assert.IsFalse(vm.IsRunning);
        }

        // ═════════════════════════════════════════════════════════════════
        //  SetCancelled
        // ═════════════════════════════════════════════════════════════════

        [Test]
        public void SetCancelled_SetsPhase()
        {
            vm.SetCancelled();

            Assert.AreEqual(ExportPhase.Cancelled, vm.Phase);
            Assert.IsNull(vm.ErrorMessage);
        }

        [Test]
        public void SetCancelled_SetsIsComplete()
        {
            vm.SetCancelled();

            Assert.IsTrue(vm.IsComplete);
            Assert.IsFalse(vm.IsRunning);
        }

        [Test]
        public void SetCancelled_ClearsErrorMessage()
        {
            vm.SetFailed("old error");
            vm.SetCancelled();

            Assert.IsNull(vm.ErrorMessage);
        }

        // ═════════════════════════════════════════════════════════════════
        //  Reset
        // ═════════════════════════════════════════════════════════════════

        [Test]
        public void Reset_ClearsAllState()
        {
            vm.SetProgress(new ExportProgress(ExportPhase.Exporting, 75f, "PhaseExporting"));
            vm.SetFailed("some error");

            vm.Reset();

            Assert.AreEqual(ExportPhase.Idle, vm.Phase);
            Assert.AreEqual(0f, vm.ProgressPercent);
            Assert.IsNull(vm.StatusMessageKey);
            Assert.IsNull(vm.ErrorMessage);
            Assert.IsNull(vm.ResultFilePath);
            Assert.IsFalse(vm.IsRunning);
            Assert.IsFalse(vm.IsComplete);
        }

        [Test]
        public void Reset_FiresPropertyChanged()
        {
            vm.SetSuccess("/some/path");
            changedProperties.Clear();

            vm.Reset();

            Assert.Contains("Phase", changedProperties);
            Assert.Contains("ProgressPercent", changedProperties);
            Assert.Contains("ResultFilePath", changedProperties);
        }

        // ═════════════════════════════════════════════════════════════════
        //  Full flow simulation
        // ═════════════════════════════════════════════════════════════════

        [Test]
        public void FullExportFlow_IdleToExportingToSuccess()
        {
            Assert.AreEqual(ExportPhase.Idle, vm.Phase);

            vm.SetProgress(new ExportProgress(ExportPhase.Exporting, 0f, "PhaseExporting"));
            Assert.IsTrue(vm.IsRunning);

            vm.SetProgress(new ExportProgress(ExportPhase.Exporting, 50f, "PhaseExporting"));
            Assert.AreEqual(50f, vm.ProgressPercent, 0.01f);

            vm.SetSuccess("/result.xlsx");
            Assert.IsTrue(vm.IsComplete);
            Assert.IsFalse(vm.IsRunning);
        }

        [Test]
        public void FullUploadFlow_ExportingToUploadingToCancelled()
        {
            vm.SetProgress(new ExportProgress(ExportPhase.Exporting, 10f, "PhaseExporting"));
            vm.SetProgress(new ExportProgress(ExportPhase.Preparing, 22f, "PhasePreparing"));
            vm.SetProgress(new ExportProgress(ExportPhase.Zipping, 40f, "PhaseZipping"));
            vm.SetProgress(new ExportProgress(ExportPhase.Uploading, 60f, "PhaseUploading"));

            Assert.IsTrue(vm.IsRunning);

            vm.SetCancelled();

            Assert.IsTrue(vm.IsComplete);
            Assert.IsFalse(vm.IsRunning);
            Assert.AreEqual(ExportPhase.Cancelled, vm.Phase);
        }

        [Test]
        public void Reset_AfterComplete_AllowsNewOperation()
        {
            vm.SetSuccess("/first.xlsx");
            Assert.IsTrue(vm.IsComplete);

            vm.Reset();
            Assert.IsFalse(vm.IsComplete);
            Assert.IsFalse(vm.IsRunning);

            vm.SetProgress(new ExportProgress(ExportPhase.Exporting, 5f, "PhaseExporting"));
            Assert.IsTrue(vm.IsRunning);
        }
    }
}
#endif
