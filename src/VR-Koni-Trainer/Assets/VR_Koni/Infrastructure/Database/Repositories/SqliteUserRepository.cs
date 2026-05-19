using System;
using System.Collections.Generic;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using VR_Koni.Core.Repositories;
using VR_Koni.Domain;
using VR_Koni.Infrastructure.Database.Connection;

namespace VR_Koni.Infrastructure.Database.Repositories
{
    /// <summary>
    /// SQLite implementation of IUserRepository. Extracts user CRUD from DataManager.
    /// </summary>
    public class SqliteUserRepository : IUserRepository
    {
        private readonly LiveDatabaseConnection db;

        public SqliteUserRepository(LiveDatabaseConnection db)
        {
            this.db = db;
        }

        /// <inheritdoc/>
        public User GetByUsername(string username)
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = "SELECT username, privilege FROM user WHERE username = @u;";
            AddParam(cmd, "@u", username);
            using IDataReader reader = cmd.ExecuteReader();
            return !reader.Read() ? null : new User(reader.GetString(0), (User.UserPrivileges)reader.GetInt16(1));
        }

        /// <inheritdoc/>
        public IReadOnlyList<User> GetAll()
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = "SELECT username, privilege FROM user;";
            List<User> list = new List<User>();
            using IDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new User(reader.GetString(0), (User.UserPrivileges)reader.GetInt16(1)));
            }

            return list;
        }
        
        public (string storedUsername, string hashedPassword, User.UserPrivileges privilege)? FindCredentials(string plainUsername)
        {
            // Try hashed username first (legacy migration), then plain text.
            string hashedName = ToSHA256(plainUsername);
            (string, string, User.UserPrivileges)? row = TryGetCredentialsRow(hashedName);
            return row ?? TryGetCredentialsRow(plainUsername);
        }

        private (string, string, User.UserPrivileges)? TryGetCredentialsRow(string username)
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = "SELECT username, password, privilege FROM user WHERE username = @u;";
            AddParam(cmd, "@u", username);
            using IDataReader reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;
            return (reader.GetString(0), reader.GetString(1), (User.UserPrivileges)reader.GetInt16(2));
        }

        /// <inheritdoc/>
        public void Insert(User user, string hashedPassword)
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();

            // Insert user row
            cmd.CommandText = "INSERT INTO user (username, password, privilege) VALUES (@username, @password, @privilege);";
            AddParam(cmd, "@username", user.Username);
            AddParam(cmd, "@password", hashedPassword);
            AddParam(cmd, "@privilege", (int)user.Privileges);
            cmd.ExecuteNonQuery();

            // Create default user_preferences row (language only; other columns have DB defaults)
            cmd.Parameters.Clear();
            cmd.CommandText = "INSERT INTO user_preferences (username, language) VALUES (@username, @language);";
            AddParam(cmd, "@username", user.Username);
            AddParam(cmd, "@language", user.Preferences.PreferredLanguage);
            cmd.ExecuteNonQuery();
        }

        /// <inheritdoc/>
        public void Update(User user)
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = "UPDATE user SET privilege = @privilege WHERE username = @username;";
            AddParam(cmd, "@username", user.Username);
            AddParam(cmd, "@privilege", (int)user.Privileges);
            cmd.ExecuteNonQuery();
        }

        /// <inheritdoc/>
        public void Delete(string username)
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = "DELETE FROM user WHERE username = @u;";
            AddParam(cmd, "@u", username);
            cmd.ExecuteNonQuery();
        }

        /// <inheritdoc/>
        public bool UsernameExists(string username)
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            cmd.CommandText = "SELECT COUNT(1) FROM user WHERE username = @u;";
            AddParam(cmd, "@u", username);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }
        
        public void MigrateHashedUsername(string hashedUsername, string plainUsername)
        {
            using IDbConnection con = db.OpenConnection();
            using IDbCommand cmd = con.CreateCommand();
            // Three tables reference username — all must be updated atomically.
            cmd.CommandText = @"
                UPDATE user             SET username = @new WHERE username = @old;
                UPDATE user_preferences SET username = @new WHERE username = @old;
                UPDATE surgery          SET username = @new WHERE username = @old;";
            AddParam(cmd, "@new", plainUsername);
            AddParam(cmd, "@old", hashedUsername);
            cmd.ExecuteNonQuery();
        }

        private static void AddParam(IDbCommand cmd, string name, object value)
        {
            IDbDataParameter p = cmd.CreateParameter();
            p.ParameterName = name;
            p.Value = value ?? DBNull.Value;
            cmd.Parameters.Add(p);
        }

        private static string ToSHA256(string s)
        {
            using SHA256 sha256 = SHA256.Create();
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(s));
            StringBuilder sb = new StringBuilder();
            foreach (byte b in bytes)
            {
                sb.Append(b.ToString("x2"));
            }

            return sb.ToString();
        }
    }
}
