using System.Collections.Generic;
using VR_Koni.Domain;

namespace VR_Koni.Core.Repositories
{
    /// <summary>
    /// Definiert den Zugriff auf die Benutzertabelle in SQLite.
    /// </summary>
    public interface IUserRepository
    {
        /// <summary>Gibt den Benutzer mit dem angegebenen Benutzernamen zurück, oder null wenn nicht gefunden.</summary>
        User GetByUsername(string username);

        /// <summary>Gibt alle gespeicherten Benutzer zurück.</summary>
        IReadOnlyList<User> GetAll();

        /// <summary>Legt einen neuen Benutzer in der Datenbank an.</summary>
        void Insert(User user);

        /// <summary>Aktualisiert die Daten eines bestehenden Benutzers.</summary>
        void Update(User user);

        /// <summary>Löscht den Benutzer mit dem angegebenen Benutzernamen.</summary>
        void Delete(string username);

        /// <summary>Gibt true zurück wenn der Benutzername bereits vergeben ist.</summary>
        bool UsernameExists(string username);
    }
}
