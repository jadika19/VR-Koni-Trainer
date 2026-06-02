using System;
using System.Data;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
using VR_Koni.Infrastructure.Database.Connection;
using VR_Koni.Infrastructure.Services;

namespace VR_Koni.Tests.Editor
{
    [TestFixture]
    public class SqliteReviewPackageValidatorTests
    {
        private string packageDir;
        private string dbPath;
        private SqliteReviewPackageValidator validator;

        private const string DbFileName = "koni.sqlite";
        private const string SurgeriesFolderName = "surgeries";

        [SetUp]
        public void SetUp()
        {
            packageDir = Path.Combine(Application.temporaryCachePath, "validator_tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(packageDir);
            dbPath = Path.Combine(packageDir, DbFileName);
            validator = new SqliteReviewPackageValidator();
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(packageDir)) Directory.Delete(packageDir, true);
        }

        [Test]
        public void Validate_ReturnsValid_ForCompletePackage()
        {
            CreateDatabase(dbPath,
                "CREATE TABLE surgery (id INTEGER PRIMARY KEY);",
                "CREATE TABLE patient_settings (patient_id INTEGER PRIMARY KEY);");
            Directory.CreateDirectory(Path.Combine(packageDir, SurgeriesFolderName));

            ReviewPackageValidationResult result =
                validator.Validate(packageDir, DbFileName, SurgeriesFolderName);

            Assert.IsTrue(result.IsValid);
            Assert.IsNull(result.ErrorMessageKey);
        }

        [Test]
        public void Validate_ReturnsInvalid_WhenTableMissing()
        {
            CreateDatabase(dbPath,
                "CREATE TABLE surgery (id INTEGER PRIMARY KEY);");
            Directory.CreateDirectory(Path.Combine(packageDir, SurgeriesFolderName));

            ReviewPackageValidationResult result =
                validator.Validate(packageDir, DbFileName, SurgeriesFolderName);

            Assert.IsFalse(result.IsValid);
            Assert.AreEqual("ReviewImportErrorTableMissing", result.ErrorMessageKey);
        }

        [Test]
        public void Validate_ReturnsInvalid_WhenSurgeriesFolderMissing()
        {
            CreateDatabase(dbPath,
                "CREATE TABLE surgery (id INTEGER PRIMARY KEY);",
                "CREATE TABLE patient_settings (patient_id INTEGER PRIMARY KEY);");

            ReviewPackageValidationResult result =
                validator.Validate(packageDir, DbFileName, SurgeriesFolderName);

            Assert.IsFalse(result.IsValid);
            Assert.AreEqual("ReviewImportErrorSurgeriesMissing", result.ErrorMessageKey);
        }

        [Test]
        public void Validate_ReturnsInvalid_WhenDatabaseUnreadable()
        {
            File.WriteAllText(dbPath, "this is definitely not a sqlite database");
            Directory.CreateDirectory(Path.Combine(packageDir, SurgeriesFolderName));

            ReviewPackageValidationResult result =
                validator.Validate(packageDir, DbFileName, SurgeriesFolderName);

            Assert.IsFalse(result.IsValid);
            Assert.AreEqual("ReviewImportErrorDatabaseUnreadable", result.ErrorMessageKey);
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
