using VR_Koni.Domain;

namespace VR_Koni.Core.Repositories
{
    /// <summary>
    /// Definiert den Zugriff auf admin-spezifische Betriebseinstellungen (gewählter Patient, Fehlergrenzen) in SQLite.
    /// </summary>
    public interface IAdminSettingsRepository
    {
        /// <summary>Gibt die Admin-Betriebseinstellungen für den angegebenen Benutzer zurück.</summary>
        AdminOperationSettings GetForUser(string username);

        /// <summary>Speichert die Admin-Betriebseinstellungen für den angegebenen Benutzer.</summary>
        void Save(string username, AdminOperationSettings settings);
    }
}
