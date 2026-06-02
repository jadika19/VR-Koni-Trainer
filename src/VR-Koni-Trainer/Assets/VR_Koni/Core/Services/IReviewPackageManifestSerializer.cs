using VR_Koni.Domain;

namespace VR_Koni.Core.Services
{
    /// <summary>
    /// Reads and writes the review package manifest (manifest.json).
    /// Implementations live in the infrastructure layer; callers depend only on this contract.
    /// </summary>
    public interface IReviewPackageManifestSerializer
    {
        /// <summary>
        /// Serializes the manifest to the given file path.
        /// </summary>
        void Write(ReviewPackageManifest manifest, string filePath);

        /// <summary>
        /// Attempts to read a manifest from the given file path.
        /// Returns false when the file is missing or cannot be parsed, so callers can fall back
        /// to synthesized metadata for legacy packages without a manifest.
        /// </summary>
        bool TryRead(string filePath, out ReviewPackageManifest manifest);
    }
}
