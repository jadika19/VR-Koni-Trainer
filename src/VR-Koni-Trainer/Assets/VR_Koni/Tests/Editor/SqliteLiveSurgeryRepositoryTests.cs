using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using VR_Koni.Domain;
using VR_Koni.Infrastructure.Database;
using VR_Koni.Infrastructure.Database.Connection;
using VR_Koni.Infrastructure.Database.Repositories;
using VR_Koni.Infrastructure.Services;

namespace VR_Koni.Tests.Editor
{
    [TestFixture]
    public class SqliteLiveSurgeryRepositoryTests
    {
        private string dbPath;
        private SqliteReviewSurgeryRepository repo;
        private ReviewDatabaseConnectionProvider provider;

        [SetUp]
        public void SetUp()
        {
            dbPath = Path.Combine(Application.temporaryCachePath, "test_repo.db");
            if (File.Exists(dbPath)) File.Delete(dbPath);

            ReviewDataSource source = new ReviewDataSource
            {
                FilePath   = dbPath,
                SourceType = ReviewDataSourceType.Live
            };

            ReviewDataSourceService service = new ReviewDataSourceService();
            service.RegisterReviewSource(source);
            service.SetCurrentReviewSource(source);

            provider = new ReviewDatabaseConnectionProvider(service);
            repo = new SqliteReviewSurgeryRepository(provider);
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }

        [Test]
        public void GetById_WorksWithLegacyFindingIdColumn()
        {
            // 1. Create a database with only finding_id
            using (IDbConnection con = provider.OpenConnection())
            {
                using (IDbCommand cmd = con.CreateCommand())
                {
                    cmd.CommandText = @"
                        CREATE TABLE surgery (
                            id INTEGER PRIMARY KEY AUTOINCREMENT,
                            username VARCHAR(256),
                            timestamp DATETIME,
                            max_depth REAL,
                            lletz INTEGER,
                            contact_time REAL,
                            sling_on_time REAL,
                            volume REAL,
                            data BLOB,
                            failure_reason BLOB,
                            koni_transform BLOB,
                            finding_id INTEGER
                        );";
                    cmd.ExecuteNonQuery();

                    cmd.CommandText = @"
                        INSERT INTO surgery (
                            username, timestamp, max_depth, lletz, contact_time, 
                            sling_on_time, volume, data, failure_reason, koni_transform, finding_id
                        ) VALUES (
                            'legacy_user', '20.05.2026 12:00:00', 9.5, 0, 5.0, 
                            10.0, 100.0, '', '0', '(0,0,0);(0,0,0,1);(5,5,5)', 77
                        );";
                    cmd.ExecuteNonQuery();
                }
            }

            // 2. Read using repository
            Surgery surgery = repo.GetById(1);

            // 3. Verify
            Assert.IsNotNull(surgery);
            Assert.AreEqual(77, surgery.PatientId);
            Assert.AreEqual("legacy_user", surgery.Username);
        }

        [Test]
        public void GetById_WorksWithNewPatientIdColumn()
        {
            // 1. Create a database with patient_id
            using (IDbConnection con = provider.OpenConnection())
            {
                using (IDbCommand cmd = con.CreateCommand())
                {
                    cmd.CommandText = @"
                        CREATE TABLE surgery (
                            id INTEGER PRIMARY KEY AUTOINCREMENT,
                            username VARCHAR(256),
                            timestamp DATETIME,
                            max_depth REAL,
                            lletz INTEGER,
                            contact_time REAL,
                            sling_on_time REAL,
                            volume REAL,
                            data BLOB,
                            failure_reason BLOB,
                            koni_transform BLOB,
                            patient_id INTEGER
                        );";
                    cmd.ExecuteNonQuery();

                    cmd.CommandText = @"
                        INSERT INTO surgery (
                            username, timestamp, max_depth, lletz, contact_time, 
                            sling_on_time, volume, data, failure_reason, koni_transform, patient_id
                        ) VALUES (
                            'new_user', '20.05.2026 12:00:00', 8.0, 0, 4.0, 
                            8.0, 80.0, '', '0', '(0,0,0);(0,0,0,1);(5,5,5)', 88
                        );";
                    cmd.ExecuteNonQuery();
                }
            }

            // 2. Read using repository
            Surgery surgery = repo.GetById(1);

            // 3. Verify
            Assert.IsNotNull(surgery);
            Assert.AreEqual(88, surgery.PatientId);
            Assert.AreEqual("new_user", surgery.Username);
        }

        [Test]
        public void Mapping_DoesNotRecalculateLletz()
        {
            // 1. Create a database with a specific LLETZ value that might differ from calculation
            // Calculation for 12mm depth with ideal range 8-10 would be abs(10-(12+1)) = 3.
            // We store 99.
            using (IDbConnection con = provider.OpenConnection())
            {
                using (IDbCommand cmd = con.CreateCommand())
                {
                    cmd.CommandText = @"
                        CREATE TABLE surgery (
                            id INTEGER PRIMARY KEY AUTOINCREMENT,
                            username VARCHAR(256),
                            timestamp DATETIME,
                            max_depth REAL,
                            lletz INTEGER,
                            contact_time REAL,
                            sling_on_time REAL,
                            volume REAL,
                            data BLOB,
                            failure_reason BLOB,
                            koni_transform BLOB,
                            patient_id INTEGER
                        );";
                    cmd.ExecuteNonQuery();

                    cmd.CommandText = @"
                        INSERT INTO surgery (
                            username, timestamp, max_depth, lletz, contact_time, 
                            sling_on_time, volume, data, failure_reason, koni_transform, patient_id
                        ) VALUES (
                            'lletz_user', '20.05.2026 12:00:00', 12.0, 99, 5.0, 
                            10.0, 100.0, '', '0', '(0,0,0);(0,0,0,1);(5,5,5)', 1
                        );";
                    cmd.ExecuteNonQuery();
                }
            }

            // 2. Read using repository
            Surgery surgery = repo.GetById(1);

            // 3. Verify LLETZ is exactly as stored
            Assert.AreEqual(99, surgery.LLETZ, "Stored LLETZ value must be preserved and not recalculated");
        }
    }
}
