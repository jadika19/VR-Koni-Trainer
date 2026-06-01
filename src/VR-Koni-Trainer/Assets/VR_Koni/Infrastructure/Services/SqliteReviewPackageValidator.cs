using System;
using System.Data;
using System.IO;
using Mono.Data.Sqlite;
using VR_Koni.Core.Services;

namespace VR_Koni.Infrastructure.Services
{
    /// <summary>
    /// Validates an extracted review package by opening its SQLite database and confirming the
    /// expected tables and the surgery asset folder are present.
    /// </summary>
    public class SqliteReviewPackageValidator : IReviewPackageValidator
    {
        private static readonly string[] requiredTables = { "surgery", "patient_settings" };

        public ReviewPackageValidationResult Validate(
            string packageDirectory,
            string dbFileName,
            string surgeriesFolderName)
        {
            if (string.IsNullOrEmpty(packageDirectory) || !Directory.Exists(packageDirectory))
                return ReviewPackageValidationResult.Invalid("ReviewImportErrorPackageMissing", packageDirectory);

            string dbPath = Path.Combine(packageDirectory, dbFileName);
            if (!File.Exists(dbPath))
                return ReviewPackageValidationResult.Invalid("ReviewImportErrorDatabaseMissing", dbFileName);

            string surgeriesPath = Path.Combine(packageDirectory, surgeriesFolderName);
            if (!Directory.Exists(surgeriesPath))
                return ReviewPackageValidationResult.Invalid("ReviewImportErrorSurgeriesMissing", surgeriesFolderName);

            try
            {
                using IDbConnection con = OpenConnection(dbPath);

                foreach (string table in requiredTables)
                {
                    if (!TableExists(con, table))
                        return ReviewPackageValidationResult.Invalid("ReviewImportErrorTableMissing", table);
                }
            }
            catch (Exception ex)
            {
                return ReviewPackageValidationResult.Invalid("ReviewImportErrorDatabaseUnreadable", ex.Message);
            }

            return ReviewPackageValidationResult.Valid();
        }

        private static IDbConnection OpenConnection(string dbPath)
        {
            SqliteConnection con = new SqliteConnection($"URI=file:{dbPath}");
            con.Open();
            return con;
        }

        private static bool TableExists(IDbConnection con, string tableName)
        {
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name=@name;";

            IDbDataParameter p = cmd.CreateParameter();
            p.ParameterName = "@name";
            p.Value = tableName;
            cmd.Parameters.Add(p);

            object result = cmd.ExecuteScalar();
            return result != null && result != DBNull.Value;
        }
    }
}
