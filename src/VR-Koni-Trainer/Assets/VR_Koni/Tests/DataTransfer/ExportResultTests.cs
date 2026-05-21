#if UNITY_EDITOR
using NUnit.Framework;
using VR_Koni.Features.DataTransfer.Data.Export;
using VR_Koni.Features.DataTransfer.Providers.Nextcloud;
using VR_Koni.Features.DataTransfer.Shared;

namespace VR_Koni.Tests.DataTransfer
{
    [TestFixture]
    public class ExportResultTests
    {
        [Test]
        public void Ok_SetsSuccessAndFilePath()
        {
            ExportResult result = ExportResult.Ok("/path/to/file.xlsx");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("/path/to/file.xlsx", result.FilePath);
            Assert.IsNull(result.ErrorMessage);
            Assert.IsFalse(result.IsCancelled);
        }

        [Test]
        public void Fail_SetsErrorMessage()
        {
            ExportResult result = ExportResult.Fail("disk full");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("disk full", result.ErrorMessage);
            Assert.IsNull(result.FilePath);
            Assert.IsFalse(result.IsCancelled);
        }

        [Test]
        public void FailWithKey_SetsErrorMessageKeyAndFallbackMessage()
        {
            ExportResult result = ExportResult.FailWithKey("NextcloudUploadFailed", "503 Service Unavailable");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("NextcloudUploadFailed", result.ErrorMessageKey);
            Assert.AreEqual("503 Service Unavailable", result.ErrorDetailMessage);
            Assert.AreEqual("503 Service Unavailable", result.ErrorMessage);
            Assert.IsFalse(result.IsCancelled);
        }

        [Test]
        public void Cancel_SetsIsCancelled()
        {
            ExportResult result = ExportResult.Cancel();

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
            ExportResult result = ExportResult.Cancel();
            Assert.IsTrue(!result.Success && result.ErrorMessage == null);
            Assert.IsTrue(result.IsCancelled);
        }
    }

    [TestFixture]
    public class TransferResultTests
    {
        [Test]
        public void Successful_SetsSuccessCodeAndTransferUrl()
        {
            TransferResult result = TransferResult.Successful("https://cloud.example.com/s/token");

            Assert.IsTrue(result.Success);
            Assert.AreEqual(TransferResultCode.Success, result.Code);
            Assert.AreEqual("https://cloud.example.com/s/token", result.TransferUrl);
            Assert.IsNull(result.DetailMessage);
        }

        [Test]
        public void Failed_SetsCodeAndDetailMessage()
        {
            TransferResult result = TransferResult.Failed(
                TransferResultCode.FileNotFound,
                "/tmp/missing.zip");

            Assert.IsFalse(result.Success);
            Assert.AreEqual(TransferResultCode.FileNotFound, result.Code);
            Assert.AreEqual("/tmp/missing.zip", result.DetailMessage);
            Assert.IsNull(result.TransferUrl);
        }
    }

    [TestFixture]
    public class NextcloudPublicShareUrlParserTests
    {
        [Test]
        public void Parse_EmptyUrl_ReturnsEmptyStatus()
        {
            ParsedNextcloudUrl result = NextcloudPublicShareUrlParser.Parse("");

            Assert.IsFalse(result.IsValid);
            Assert.AreEqual(NextcloudPublicShareUrlValidationStatus.Empty, result.ValidationStatus);
        }

        [Test]
        public void Parse_InvalidUrl_ReturnsInvalidFormatStatus()
        {
            ParsedNextcloudUrl result = NextcloudPublicShareUrlParser.Parse("not a url");

            Assert.IsFalse(result.IsValid);
            Assert.AreEqual(NextcloudPublicShareUrlValidationStatus.InvalidFormat, result.ValidationStatus);
        }

        [Test]
        public void Parse_NonHttpScheme_ReturnsInvalidSchemeStatus()
        {
            ParsedNextcloudUrl result = NextcloudPublicShareUrlParser.Parse("ftp://cloud.example.com/s/token");

            Assert.IsFalse(result.IsValid);
            Assert.AreEqual(NextcloudPublicShareUrlValidationStatus.InvalidScheme, result.ValidationStatus);
        }

        [Test]
        public void Parse_SharePath_ExtractsTokenAndBaseUrl()
        {
            ParsedNextcloudUrl result = NextcloudPublicShareUrlParser.Parse("https://cloud.example.com/s/token");

            Assert.IsTrue(result.IsValid);
            Assert.AreEqual("token", result.ShareToken);
            Assert.AreEqual("https://cloud.example.com", result.WebDavBaseUrl);
        }

        [Test]
        public void Parse_IndexPhpSharePath_ExtractsToken()
        {
            ParsedNextcloudUrl result = NextcloudPublicShareUrlParser.Parse("https://cloud.example.com/index.php/s/token");

            Assert.IsTrue(result.IsValid);
            Assert.AreEqual("token", result.ShareToken);
        }

        [Test]
        public void Parse_TrailingSlash_ExtractsToken()
        {
            ParsedNextcloudUrl result = NextcloudPublicShareUrlParser.Parse("https://cloud.example.com/s/token/");

            Assert.IsTrue(result.IsValid);
            Assert.AreEqual("token", result.ShareToken);
        }

        [Test]
        public void Parse_FallbackLastSegment_ExtractsToken()
        {
            ParsedNextcloudUrl result = NextcloudPublicShareUrlParser.Parse("https://cloud.example.com/public/token");

            Assert.IsTrue(result.IsValid);
            Assert.AreEqual("token", result.ShareToken);
        }

        [Test]
        public void Parse_CustomPort_IncludesPortInBaseUrl()
        {
            ParsedNextcloudUrl result = NextcloudPublicShareUrlParser.Parse("https://cloud.example.com:8443/s/token");

            Assert.IsTrue(result.IsValid);
            Assert.AreEqual("https://cloud.example.com:8443", result.WebDavBaseUrl);
        }
    }

    [TestFixture]
    public class NextcloudPublicShareClientTests
    {
        [Test]
        public void GetWebDavFileUrl_EscapesRemoteFileName()
        {
            ParsedNextcloudUrl url = NextcloudPublicShareUrlParser.Parse("https://cloud.example.com/s/token");

            string result = NextcloudPublicShareClient.GetWebDavFileUrl(url, "upload file.zip");

            Assert.AreEqual(
                "https://cloud.example.com/public.php/dav/files/token/upload%20file.zip",
                result);
        }
    }

    [TestFixture]
    public class NextcloudPublicShareProviderTests
    {
        [Test]
        public void NewProvider_IsNotReady()
        {
            NextcloudPublicShareProvider provider = new();

            Assert.IsFalse(provider.IsReady);
        }

        [Test]
        public void Configure_InvalidUrl_SetsNotReady()
        {
            NextcloudPublicShareProvider provider = new();

            provider.Configure(NextcloudPublicShareUrlParser.Parse(""));

            Assert.IsFalse(provider.IsReady);
        }

        [Test]
        public void Configure_ValidUrl_SetsReady()
        {
            NextcloudPublicShareProvider provider = new();

            provider.Configure(NextcloudPublicShareUrlParser.Parse("https://cloud.example.com/s/token"));

            Assert.IsTrue(provider.IsReady);
        }

        [Test]
        public void Configure_RaisesReadyStateChangedOnlyWhenValueChanges()
        {
            NextcloudPublicShareProvider provider = new();
            int eventCount = 0;
            bool lastReadyState = false;
            provider.OnReadyStateChanged += isReady =>
            {
                eventCount++;
                lastReadyState = isReady;
            };

            provider.Configure(NextcloudPublicShareUrlParser.Parse(""));
            provider.Configure(NextcloudPublicShareUrlParser.Parse("https://cloud.example.com/s/token"));
            provider.Configure(NextcloudPublicShareUrlParser.Parse("https://cloud.example.com/s/token2"));

            Assert.AreEqual(1, eventCount);
            Assert.IsTrue(lastReadyState);
        }

        [Test]
        public void UploadAsync_NotReady_ReturnsProviderNotReady()
        {
            NextcloudPublicShareProvider provider = new();

            TransferResult result = provider.UploadAsync("/tmp/file.zip", null).GetAwaiter().GetResult();

            Assert.IsFalse(result.Success);
            Assert.AreEqual(TransferResultCode.ProviderNotReady, result.Code);
        }

        [Test]
        public void UploadAsync_MissingFile_ReturnsFileNotFound()
        {
            NextcloudPublicShareProvider provider = new();
            provider.Configure(NextcloudPublicShareUrlParser.Parse("https://cloud.example.com/s/token"));

            TransferResult result = provider.UploadAsync("/tmp/vr-koni-missing-upload.zip", null)
                .GetAwaiter()
                .GetResult();

            Assert.IsFalse(result.Success);
            Assert.AreEqual(TransferResultCode.FileNotFound, result.Code);
            Assert.AreEqual("/tmp/vr-koni-missing-upload.zip", result.DetailMessage);
        }
    }
}
#endif
