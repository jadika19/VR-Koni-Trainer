namespace VR_Koni.Core.Services
{
    /// <summary>
    /// Validates an extracted review package before it is committed as a selectable data source.
    /// Implementations live in the infrastructure layer (SQLite); callers depend only on this contract.
    /// </summary>
    public interface IReviewPackageValidator
    {
        /// <summary>
        /// Confirms the package directory contains a readable database with the expected tables
        /// and the surgery asset folder. The database and folder names come from the package manifest
        /// (or synthesized defaults for legacy packages without a manifest).
        /// </summary>
        ReviewPackageValidationResult Validate(string packageDirectory, string dbFileName, string surgeriesFolderName);
    }
}
