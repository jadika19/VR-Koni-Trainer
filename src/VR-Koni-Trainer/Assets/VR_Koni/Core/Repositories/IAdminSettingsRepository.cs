using VR_Koni.Domain;

namespace VR_Koni.Core.Repositories
{
    /// <summary>
    /// Defines access to admin-specific operation settings (selected patient, failure thresholds) in SQLite.
    /// </summary>
    public interface IAdminSettingsRepository
    {
        /// <summary>Returns the admin operation settings for the given user.</summary>
        AdminOperationSettings GetForUser(string username);

        /// <summary>Saves the admin operation settings for the given user.</summary>
        void Save(string username, AdminOperationSettings settings);
    }
}
