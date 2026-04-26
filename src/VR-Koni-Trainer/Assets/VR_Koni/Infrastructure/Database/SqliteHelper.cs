using System;
using System.Data;
using Mono.Data.Sqlite;

namespace VR_Koni.Infrastructure.Database
{
    /// <summary>
    /// Shared SQLite utilities used by all repository implementations.
    /// 
    /// Provides connection management and parameterized query helpers
    /// to avoid duplication across PatientRepository, SurgeryRepository,
    /// UserRepository, etc.
    /// </summary>
    public static class SqliteHelper
    {
        /// <summary>
        /// Opens a new SQLite connection to the given database file.
        /// Caller is responsible for disposing the connection (use 'using').
        /// </summary>
        public static IDbConnection OpenConnection(string dbPath)
        {
            var con = new SqliteConnection($"URI=file:{dbPath}");
            con.Open();
            return con;
        }

        /// <summary>
        /// Adds a single parameter to the command.
        /// Null values are converted to DBNull.Value.
        /// </summary>
        public static void AddParam(IDbCommand cmd, string name, object value)
        {
            var p = cmd.CreateParameter();
            p.ParameterName = name;
            p.Value = value ?? DBNull.Value;
            cmd.Parameters.Add(p);
        }

        /// <summary>
        /// Executes a non-query command with the given SQL and parameters.
        /// Parameters are passed as alternating name/value pairs:
        /// ("@id", 42, "@name", "Alice")
        /// </summary>
        public static int ExecuteNonQuery(string dbPath, string sql, params object[] nameValuePairs)
        {
            using var con = OpenConnection(dbPath);
            using var cmd = con.CreateCommand();
            cmd.CommandText = sql;
            AddParams(cmd, nameValuePairs);
            return cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// Executes a scalar query and returns the result, or null.
        /// Parameters are passed as alternating name/value pairs.
        /// </summary>
        public static object ExecuteScalar(string dbPath, string sql, params object[] nameValuePairs)
        {
            using var con = OpenConnection(dbPath);
            using var cmd = con.CreateCommand();
            cmd.CommandText = sql;
            AddParams(cmd, nameValuePairs);
            return cmd.ExecuteScalar();
        }

        /// <summary>
        /// Adds multiple parameters from alternating name/value pairs.
        /// Example: AddParams(cmd, "@id", 42, "@name", "Alice")
        /// </summary>
        public static void AddParams(IDbCommand cmd, params object[] nameValuePairs)
        {
            if (nameValuePairs.Length % 2 != 0)
                throw new ArgumentException("Parameters must be alternating name/value pairs.");

            for (int i = 0; i < nameValuePairs.Length; i += 2)
            {
                AddParam(cmd, (string)nameValuePairs[i], nameValuePairs[i + 1]);
            }
        }
    }
}
