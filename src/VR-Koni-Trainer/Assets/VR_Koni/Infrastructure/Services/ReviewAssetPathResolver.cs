using System.IO;
using VR_Koni.Core.Services;
using VR_Koni.Domain;

namespace VR_Koni.Infrastructure.Services
{
    /// <summary>
    /// Builds surgery image folder paths under the active review source's RootPath.
    /// For the live source RootPath is Application.persistentDataPath, reproducing
    /// the historical Surgery.GetImagePath() layout.
    /// </summary>
    public class ReviewAssetPathResolver : IReviewAssetPathResolver
    {
        private readonly IReviewDataSourceService reviewDataSource;

        public ReviewAssetPathResolver(IReviewDataSourceService reviewDataSource)
        {
            this.reviewDataSource = reviewDataSource;
        }

        /// <inheritdoc/>
        public string GetSurgeryImageFolder(ReviewDataSource source, Surgery surgery) =>
            Path.Combine(source.RootPath, "surgeries", surgery.Id.ToString());

        /// <inheritdoc/>
        public string GetSurgeryImageFolder(Surgery surgery) =>
            GetSurgeryImageFolder(reviewDataSource.CurrentReviewSource, surgery);
    }
}
