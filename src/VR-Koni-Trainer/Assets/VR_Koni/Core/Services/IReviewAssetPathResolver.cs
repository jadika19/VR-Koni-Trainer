using VR_Koni.Domain;

namespace VR_Koni.Core.Services
{
    /// <summary>
    /// Resolves the on-disk image folder for a surgery, honouring the active review source.
    /// </summary>
    public interface IReviewAssetPathResolver
    {
        /// <summary>Returns the surgery image folder for the given review source.</summary>
        string GetSurgeryImageFolder(ReviewDataSource source, Surgery surgery);

        /// <summary>Returns the surgery image folder for the active review source.</summary>
        string GetSurgeryImageFolder(Surgery surgery);
    }
}
