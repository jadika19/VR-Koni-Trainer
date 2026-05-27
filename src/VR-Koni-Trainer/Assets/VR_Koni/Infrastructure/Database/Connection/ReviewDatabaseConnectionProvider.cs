using System.Data;
using Mono.Data.Sqlite;
using VR_Koni.Core.Services;

namespace VR_Koni.Infrastructure.Database.Connection
{
    public class ReviewDatabaseConnectionProvider : IReviewDatabaseConnectionProvider
    {
        private readonly IReviewDataSourceService _service;

        public ReviewDatabaseConnectionProvider(IReviewDataSourceService service)
        {
            _service = service;
        }

        public string CurrentDbPath => _service.CurrentReviewSource.FilePath;

        public IDbConnection OpenConnection()
        {
            SqliteConnection con = new SqliteConnection($"URI=file:{CurrentDbPath}");
            con.Open();
            return con;
        }
    }
}
