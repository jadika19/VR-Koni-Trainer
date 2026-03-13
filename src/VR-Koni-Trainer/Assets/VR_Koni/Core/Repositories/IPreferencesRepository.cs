using System.Threading.Tasks;
using VR_Koni.Domain;

namespace VR_Koni.Core.Repositories
{
    //// <summary>
    /// Defines access to user-specific settings (language, volume, handedness, Nextcloud URL) in SQLite.
    /// </summary>
    public interface IPreferencesRepository
    {
        /// <summary>Returns the settings for the given user.</summary>
        UserPreferences GetForUser(string username);

        /// <summary>Saves the settings for the given user asynchronously.</summary>
        Task SaveAsync(string username, UserPreferences prefs);
    }
}
