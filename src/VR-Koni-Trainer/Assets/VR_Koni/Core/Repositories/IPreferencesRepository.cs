using System.Threading.Tasks;
using VR_Koni.Domain;

namespace VR_Koni.Core.Repositories
{
    /// <summary>
    /// Definiert den Zugriff auf benutzerspezifische Einstellungen (Sprache, Lautstärke, Händigkeit, Nextcloud-URL) in SQLite.
    /// </summary>
    public interface IPreferencesRepository
    {
        /// <summary>Gibt die Einstellungen des angegebenen Benutzers zurück.</summary>
        UserPreferences GetForUser(string username);

        /// <summary>Speichert die Einstellungen des angegebenen Benutzers asynchron.</summary>
        Task SaveAsync(string username, UserPreferences prefs);
    }
}
