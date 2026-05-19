using System.Data;
using Mono.Data.Sqlite;

namespace VR_Koni.Infrastructure.Database.Connection
{
    public class AbstractDatabaseConnection
    {
        protected string ConnectionString { get; set; }
        public string DbPath { get; private set; }

        protected AbstractDatabaseConnection(string dbPath)
        {
            DbPath           = dbPath;
            ConnectionString = $"URI=file:{dbPath}";
        }

        public IDbConnection OpenConnection()
        {
            SqliteConnection con = new(ConnectionString);
            con.Open();
            return con;
        }
    }
}
