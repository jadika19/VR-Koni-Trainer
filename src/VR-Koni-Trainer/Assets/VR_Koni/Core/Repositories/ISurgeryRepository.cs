using System.Collections.Generic;
using VR_Koni.Domain;

namespace VR_Koni.Core.Repositories
{
    /// <summary>
    /// Definiert den Zugriff auf Operationsdaten und zugehörige Frame-Daten in SQLite.
    /// </summary>
    public interface ISurgeryRepository
    {
        /// <summary>Gibt die Operation mit der angegebenen ID zurück.</summary>
        Surgery GetById(int id);

        /// <summary>Gibt alle Operationen des angegebenen Benutzers zurück.</summary>
        IReadOnlyList<Surgery> GetByUsername(string username);

        /// <summary>Speichert eine neue Operation in der Datenbank.</summary>
        void Insert(Surgery surgery);

        /// <summary>Löscht die Operation mit der angegebenen ID.</summary>
        void Delete(int id);

        /// <summary>Speichert die binären Frame-Daten einer Operation auf dem Dateisystem.</summary>
        void SaveFrameData(int surgeryId, byte[] frameData);

        /// <summary>Lädt die gespeicherten Frame-Daten einer Operation.</summary>
        byte[] LoadFrameData(int surgeryId);
    }
}
