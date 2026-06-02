using System;
using System.Data;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using VR_Koni.Domain;
using VR_Koni.Infrastructure.Database.Connection;
using VR_Koni.Infrastructure.Services;

namespace VR_Koni.Tests.Editor
{
    [TestFixture]
    public class DownloadedReviewSourceRegistryTests
    {
        private string root;
        private ReviewDataSourceService reviewDataSourceService;
        private DownloadedReviewSourceRegistry registry;

        [SetUp]
        public void SetUp()
        {
            root = Path.Combine(Application.temporaryCachePath, "registry_tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);

            reviewDataSourceService = new ReviewDataSourceService();
            registry = new DownloadedReviewSourceRegistry(
                reviewDataSourceService,
                new ReviewPackageManifestSerializer(),
                new SqliteReviewPackageValidator(),
                root);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        [Test]
        public void RescanAndRegisterAll_RegistersOnlyValidPackages()
        {
            string validDir = CreateValidPackage("pkg-valid", "Device A", "dev-a");
            CreateInvalidPackage("pkg-invalid");

            registry.RescanAndRegisterAll();

            Assert.AreEqual(1, reviewDataSourceService.AvailableReviewSources.Count);
            ReviewDataSource source = reviewDataSourceService.AvailableReviewSources[0];
            Assert.AreEqual(ReviewDataSourceType.Downloaded, source.SourceType);
            Assert.AreEqual("Device A", source.Name);
            Assert.AreEqual("dev-a", source.DeviceId);
            Assert.AreEqual(Path.Combine(validDir, "koni.sqlite"), source.FilePath);
            Assert.AreEqual(validDir, source.RootPath);
        }

        [Test]
        public void RescanAndRegisterAll_IsIdempotent()
        {
            CreateValidPackage("pkg-valid", "Device A", "dev-a");

            registry.RescanAndRegisterAll();
            registry.RescanAndRegisterAll();

            Assert.AreEqual(1, reviewDataSourceService.AvailableReviewSources.Count);
        }

        private string CreateValidPackage(string folderName, string deviceName, string deviceId)
        {
            string dir = Path.Combine(root, folderName);
            Directory.CreateDirectory(dir);
            Directory.CreateDirectory(Path.Combine(dir, "surgeries"));

            CreateDatabase(Path.Combine(dir, "koni.sqlite"),
                "CREATE TABLE surgery (id INTEGER PRIMARY KEY);",
                "CREATE TABLE patient_settings (patient_id INTEGER PRIMARY KEY);");

            ReviewPackageManifest manifest = new()
            {
                SchemaVersion = 1,
                PackageId = folderName,
                DeviceId = deviceId,
                DeviceName = deviceName,
                CreatedAtUtc = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc),
                DbFileName = "koni.sqlite",
                SurgeriesFolderName = "surgeries"
            };
            new ReviewPackageManifestSerializer().Write(manifest, Path.Combine(dir, "manifest.json"));

            return dir;
        }

        private string CreateInvalidPackage(string folderName)
        {
            string dir = Path.Combine(root, folderName);
            Directory.CreateDirectory(dir);
            Directory.CreateDirectory(Path.Combine(dir, "surgeries"));

            // Missing the required patient_settings table makes validation fail.
            CreateDatabase(Path.Combine(dir, "koni.sqlite"),
                "CREATE TABLE surgery (id INTEGER PRIMARY KEY);");

            return dir;
        }

        private static void CreateDatabase(string path, params string[] statements)
        {
            ReviewDataSource source = new ReviewDataSource
            {
                FilePath = path,
                SourceType = ReviewDataSourceType.Live
            };

            ReviewDataSourceService service = new ReviewDataSourceService();
            service.RegisterReviewSource(source);
            service.SetCurrentReviewSource(source);

            ReviewDatabaseConnectionProvider provider = new ReviewDatabaseConnectionProvider(service);

            using IDbConnection con = provider.OpenConnection();
            foreach (string statement in statements)
            {
                using IDbCommand cmd = con.CreateCommand();
                cmd.CommandText = statement;
                cmd.ExecuteNonQuery();
            }
        }
    }
}
