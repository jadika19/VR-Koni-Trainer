#if UNITY_EDITOR
using NUnit.Framework;
using VR_Koni.Features.DataTransfer.Data;

namespace VR_Koni.Tests.Export
{
    [TestFixture]
    public class ExportResultTests
    {
        [Test]
        public void Ok_SetsSuccessAndFilePath()
        {
            var result = ExportResult.Ok("/path/to/file.xlsx");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("/path/to/file.xlsx", result.FilePath);
            Assert.IsNull(result.ErrorMessage);
            Assert.IsFalse(result.IsCancelled);
        }

        [Test]
        public void Fail_SetsErrorMessage()
        {
            var result = ExportResult.Fail("disk full");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("disk full", result.ErrorMessage);
            Assert.IsNull(result.FilePath);
            Assert.IsFalse(result.IsCancelled);
        }

        [Test]
        public void FailWithKey_SetsErrorMessageKeyAndFallbackMessage()
        {
            var result = ExportResult.FailWithKey("NextcloudUploadFailed", "503 Service Unavailable");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("NextcloudUploadFailed", result.ErrorMessageKey);
            Assert.AreEqual("503 Service Unavailable", result.ErrorDetailMessage);
            Assert.AreEqual("503 Service Unavailable", result.ErrorMessage);
            Assert.IsFalse(result.IsCancelled);
        }

        [Test]
        public void Cancel_SetsIsCancelled()
        {
            var result = ExportResult.Cancel();

            Assert.IsFalse(result.Success);
            Assert.IsNull(result.ErrorMessage);
            Assert.IsNull(result.FilePath);
            Assert.IsTrue(result.IsCancelled);
        }

        [Test]
        public void IsCancelled_FalseForOk()
        {
            Assert.IsFalse(ExportResult.Ok("/file").IsCancelled);
        }

        [Test]
        public void IsCancelled_FalseForFail()
        {
            Assert.IsFalse(ExportResult.Fail("error").IsCancelled);
        }

        [Test]
        public void IsCancelled_TrueOnlyWhenNotSuccessAndNoError()
        {
            // This is the contract: Cancel() = !Success + null ErrorMessage
            var result = ExportResult.Cancel();
            Assert.IsTrue(!result.Success && result.ErrorMessage == null);
            Assert.IsTrue(result.IsCancelled);
        }
    }
}
#endif
