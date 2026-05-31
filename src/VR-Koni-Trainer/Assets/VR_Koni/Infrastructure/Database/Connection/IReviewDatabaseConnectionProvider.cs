using System.Data;

namespace VR_Koni.Infrastructure.Database.Connection
{
    public interface IReviewDatabaseConnectionProvider
    {
        string CurrentDbPath { get; }
        IDbConnection OpenConnection();
    }
}
