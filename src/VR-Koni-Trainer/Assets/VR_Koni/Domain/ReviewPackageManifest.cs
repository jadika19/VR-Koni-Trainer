using System;

namespace VR_Koni.Domain
{
    /// <summary>
    /// Metadata describing an exported review package (serialized as manifest.json at the package root).
    /// Travels inside the uploaded archive so a downloaded package can be identified and registered
    /// as a read-only review source without inspecting the database first.
    /// </summary>
    public class ReviewPackageManifest
    {
        public int SchemaVersion { get; set; }
        public string PackageId { get; set; }
        public string DeviceId { get; set; }
        public string DeviceName { get; set; }
        public string AppVersion { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public string DbFileName { get; set; }
        public string SurgeriesFolderName { get; set; }
        public int SurgeryCount { get; set; }
    }
}
