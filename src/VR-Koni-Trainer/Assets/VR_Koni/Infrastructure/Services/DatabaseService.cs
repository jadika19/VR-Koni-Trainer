using System.Threading.Tasks;
using VR_Koni.Core.Services;

namespace VR_Koni.Infrastructure.Services
{
    /// <summary>
    /// Implements IDatabaseService for the SQLite-backed infrastructure.
    /// All repository operations use short-lived connections (using statements),
    /// so no explicit connection teardown is needed — only a brief delay
    /// to allow any in-flight file handles to release before the DB is copied.
    /// </summary>
    public class DatabaseService : IDatabaseService
    {
        public async Task PrepareForUploadAsync()
        {
            await Task.Delay(100);
        }
    }
}
