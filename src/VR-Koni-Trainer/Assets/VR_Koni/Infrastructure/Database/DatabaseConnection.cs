using System.Data;
using Mono.Data.Sqlite;

namespace VR_Koni.Infrastructure.Database
{
    /// <summary>
    /// Thin injectable wrapper around a SQLite connection string.
    /// Repositories call OpenConnection() to get a short-lived IDbConnection.
    /// DatabaseMigrator uses DbPath for the File.Exists fresh-install check.
    /// </summary>
    public class DatabaseConnection
    {
        private readonly string connectionString;

        /// <summary>Absolute file-system path to the SQLite database file.</summary>
        public string DbPath { get; }

        public DatabaseConnection(string dbPath)
        {
            DbPath            = dbPath;
            connectionString = $"URI=file:{dbPath}";
        }

        /// <summary>Opens a new SQLite connection. The caller is responsible for disposing it (using statement).</summary>
        public IDbConnection OpenConnection()
        {
            SqliteConnection con = new SqliteConnection(connectionString);
            con.Open();
            return con;
        }
    }
}
