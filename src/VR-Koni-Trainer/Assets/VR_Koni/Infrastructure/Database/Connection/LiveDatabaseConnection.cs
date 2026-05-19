namespace VR_Koni.Infrastructure.Database.Connection
{
    /// <summary>
    /// Thin injectable wrapper around a SQLite connection string.
    /// Repositories call OpenConnection() to get a short-lived IDbConnection.
    /// DatabaseMigrator uses DbPath for the File.Exists fresh-install check.
    /// </summary>
    public class LiveDatabaseConnection : AbstractDatabaseConnection
    {
        public LiveDatabaseConnection(string dbPath) : base(dbPath) { }
    }
}
