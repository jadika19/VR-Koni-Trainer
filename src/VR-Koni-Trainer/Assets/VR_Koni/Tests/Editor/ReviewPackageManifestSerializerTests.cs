using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using VR_Koni.Domain;
using VR_Koni.Infrastructure.Services;

namespace VR_Koni.Tests.Editor
{
    [TestFixture]
    public class ReviewPackageManifestSerializerTests
    {
        private string filePath;
        private ReviewPackageManifestSerializer serializer;

        [SetUp]
        public void SetUp()
        {
            filePath = Path.Combine(Application.temporaryCachePath, "test_manifest.json");
            if (File.Exists(filePath)) File.Delete(filePath);
            serializer = new ReviewPackageManifestSerializer();
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(filePath)) File.Delete(filePath);
        }

        [Test]
        public void WriteThenRead_RoundTripsAllFields()
        {
            ReviewPackageManifest manifest = new ReviewPackageManifest
            {
                SchemaVersion = 1,
                PackageId = "abc123",
                DeviceId = "device-1",
                DeviceName = "Quest 3",
                AppVersion = "1.4.0",
                CreatedAtUtc = new DateTime(2026, 5, 31, 10, 0, 0, DateTimeKind.Utc),
                DbFileName = "koni.sqlite",
                SurgeriesFolderName = "surgeries",
                SurgeryCount = 7
            };

            serializer.Write(manifest, filePath);

            Assert.IsTrue(serializer.TryRead(filePath, out ReviewPackageManifest loaded));
            Assert.IsNotNull(loaded);
            Assert.AreEqual(manifest.SchemaVersion, loaded.SchemaVersion);
            Assert.AreEqual(manifest.PackageId, loaded.PackageId);
            Assert.AreEqual(manifest.DeviceId, loaded.DeviceId);
            Assert.AreEqual(manifest.DeviceName, loaded.DeviceName);
            Assert.AreEqual(manifest.AppVersion, loaded.AppVersion);
            Assert.AreEqual(manifest.CreatedAtUtc, loaded.CreatedAtUtc);
            Assert.AreEqual(manifest.DbFileName, loaded.DbFileName);
            Assert.AreEqual(manifest.SurgeriesFolderName, loaded.SurgeriesFolderName);
            Assert.AreEqual(manifest.SurgeryCount, loaded.SurgeryCount);
        }

        [Test]
        public void TryRead_ReturnsFalse_ForMissingFile()
        {
            string missing = Path.Combine(Application.temporaryCachePath, "does_not_exist.json");
            if (File.Exists(missing)) File.Delete(missing);

            Assert.IsFalse(serializer.TryRead(missing, out ReviewPackageManifest manifest));
            Assert.IsNull(manifest);
        }

        [Test]
        public void TryRead_ReturnsFalse_ForCorruptJson()
        {
            File.WriteAllText(filePath, "{ this is not valid json ");

            Assert.IsFalse(serializer.TryRead(filePath, out ReviewPackageManifest manifest));
            Assert.IsNull(manifest);
        }
    }
}
