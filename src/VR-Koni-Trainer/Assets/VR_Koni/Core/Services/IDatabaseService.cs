using System.Threading.Tasks;

namespace VR_Koni.Core.Services
{
    /// <summary>
    /// Abstracts database-level operations needed outside of individual repositories.
    /// </summary>
    public interface IDatabaseService
    {
        /// <summary>
        /// Ensures all in-flight writes are flushed and file handles are released
        /// so the database file can safely be copied for upload.
        /// </summary>
        Task PrepareForUploadAsync();
    }
}
