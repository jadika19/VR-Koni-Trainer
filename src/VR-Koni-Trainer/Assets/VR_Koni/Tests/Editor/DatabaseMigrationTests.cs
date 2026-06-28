using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using VR_Koni.Domain;
using VR_Koni.Infrastructure.Database;
using VR_Koni.Infrastructure.Database.Repositories;

namespace VR_Koni.Tests.Editor
{
    [TestFixture]
    public class DatabaseMigrationTests
    {
        private string dbPath;
        private DatabaseConnection db;
        private DatabaseMigrator migrator;

        [SetUp]
        public void SetUp()
        {
            dbPath = Path.Combine(Application.temporaryCachePath, "test_migration.db");
            if (File.Exists(dbPath)) File.Delete(dbPath);
            db = new DatabaseConnection(dbPath);
            migrator = new DatabaseMigrator(db);
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }

        [Test]
        public void MigrationV6_AddsPatientIdColumnAndCopiesData()
        {
            // 1. Create a V5 database manually
            using (IDbConnection con = db.OpenConnection())
            {
                using (IDbCommand cmd = con.CreateCommand())
                {
                    cmd.CommandText = @"
                        CREATE TABLE surgery (
                            id INTEGER PRIMARY KEY AUTOINCREMENT,
                            username VARCHAR(256),
                            timestamp DATETIME,
                            finding_id INTEGER,
                            lletz INTEGER
                        );";
                    cmd.ExecuteNonQuery();

                    cmd.CommandText = "INSERT INTO surgery (username, timestamp, finding_id, lletz) VALUES ('testuser', '20.05.2026 12:00:00', 42, 5);";
                    cmd.ExecuteNonQuery();

                    cmd.CommandText = "PRAGMA user_version = 5;";
                    cmd.ExecuteNonQuery();
                }
            }

            // 2. Run migrator
            migrator.MigrateIfNeeded();

            // 3. Verify column exists and data is migrated
            using (IDbConnection con = db.OpenConnection())
            {
                using (IDbCommand cmd = con.CreateCommand())
                {
                    cmd.CommandText = "PRAGMA table_info(surgery);";
                    bool hasPatientId = false;
                    using (IDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (reader.GetString(1) == "patient_id") hasPatientId = true;
                        }
                    }
                    Assert.IsTrue(hasPatientId, "patient_id column should exist after migration");

                    cmd.CommandText = "SELECT patient_id, lletz FROM surgery WHERE username = 'testuser';";
                    using (IDataReader reader = cmd.ExecuteReader())
                    {
                        Assert.IsTrue(reader.Read());
                        Assert.AreEqual(42, reader.GetInt32(0), "patient_id should be copied from finding_id");
                        Assert.AreEqual(5, reader.GetInt32(1), "lletz should be preserved");
                    }
                }
            }
        }

        [Test]
        public void MigrationV8_AddsReferenceDepthColumns()
        {
            using (IDbConnection con = db.OpenConnection())
            {
                using (IDbCommand cmd = con.CreateCommand())
                {
                    cmd.CommandText = @"
                        CREATE TABLE surgery (
                            id INTEGER PRIMARY KEY AUTOINCREMENT,
                            username VARCHAR(256),
                            timestamp DATETIME,
                            patient_id INTEGER,
                            lletz INTEGER,
                            sling_id INTEGER
                        );";
                    cmd.ExecuteNonQuery();

                    cmd.CommandText = "PRAGMA user_version = 7;";
                    cmd.ExecuteNonQuery();
                }
            }

            migrator.MigrateIfNeeded();

            using (IDbConnection con = db.OpenConnection())
            {
                using (IDbCommand cmd = con.CreateCommand())
                {
                    cmd.CommandText = "PRAGMA table_info(surgery);";
                    bool hasReferenceDepthMin = false;
                    bool hasReferenceDepthMax = false;
                    using (IDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string columnName = reader.GetString(1);
                            if (columnName == "reference_depth_min") hasReferenceDepthMin = true;
                            if (columnName == "reference_depth_max") hasReferenceDepthMax = true;
                        }
                    }

                    Assert.IsTrue(hasReferenceDepthMin, "reference_depth_min column should exist after migration");
                    Assert.IsTrue(hasReferenceDepthMax, "reference_depth_max column should exist after migration");
                }
            }
        }
    }
}
