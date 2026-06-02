using System;
using NUnit.Framework;
using VR_Koni.Core;

namespace VR_Koni.Tests.Editor
{
    [TestFixture]
    public class ReviewPackageFileNameTests
    {
        [Test]
        public void BuildThenParse_RoundTripsDeviceIdAndTimestamp()
        {
            DateTime uploadedAt = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);

            string fileName = ReviewPackageFileName.Build("device-1", uploadedAt);
            bool parsed = ReviewPackageFileName.TryParse(fileName, out string deviceId, out DateTime parsedAt);

            Assert.IsTrue(parsed);
            Assert.AreEqual("device-1", deviceId);
            Assert.AreEqual(uploadedAt, parsedAt);
        }

        [Test]
        public void Build_SanitizesSeparatorAndUnsafeCharacters()
        {
            DateTime uploadedAt = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);

            string fileName = ReviewPackageFileName.Build("a_b/c", uploadedAt);
            bool parsed = ReviewPackageFileName.TryParse(fileName, out string deviceId, out DateTime _);

            Assert.IsTrue(parsed);
            Assert.AreEqual("a-b-c", deviceId);
        }

        [Test]
        public void TryParse_ReturnsFalse_ForLegacyTimestampedName()
        {
            bool parsed = ReviewPackageFileName.TryParse(
                "upload_20240101_120000.zip", out string deviceId, out DateTime uploadedAt);

            Assert.IsFalse(parsed);
            Assert.AreEqual("", deviceId);
            Assert.AreEqual(default(DateTime), uploadedAt);
        }

        [Test]
        public void TryParse_ReturnsFalse_ForNonZipName()
        {
            bool parsed = ReviewPackageFileName.TryParse(
                "device-1_2024-01-02T03-04-05.txt", out string _, out DateTime _);

            Assert.IsFalse(parsed);
        }

        [Test]
        public void TryParse_ReturnsFalse_ForNullOrEmpty()
        {
            Assert.IsFalse(ReviewPackageFileName.TryParse(null, out string _, out DateTime _));
            Assert.IsFalse(ReviewPackageFileName.TryParse("", out string _, out DateTime _));
        }
    }
}
