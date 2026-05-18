using System.Collections.Generic;
using VR_Koni.Domain;

namespace VR_Koni.Core.Repositories
{
    /// <summary>
    /// Defines access to surgery data and associated frame data in SQLite.
    /// </summary>
    public interface ISurgeryRepository
    {
        /// <summary>Returns the surgery with the given ID.</summary>
        Surgery GetById(int id);

        /// <summary>Returns all surgeries for the given user.</summary>
        IReadOnlyList<Surgery> GetByUsername(string username);

        IReadOnlyList<Surgery> GetAllExcludingAdmin();

        /// <summary>Saves a new surgery to the database.</summary>
        void Insert(Surgery surgery);

        /// <summary>Updates an existing surgery identified by <see cref="Surgery.Id"/>.</summary>
        void Update(Surgery surgery);

        /// <summary>Deletes the surgery with the given ID.</summary>
        void Delete(int id);

        /// <summary>Saves the binary frame data of a surgery to the file system.</summary>
        void SaveFrameData(int surgeryId, byte[] frameData);

        /// <summary>Loads the stored surgery frame data of a surgery.</summary>
        byte[] LoadSurgeryFrameData(int surgeryId);
    }
}
