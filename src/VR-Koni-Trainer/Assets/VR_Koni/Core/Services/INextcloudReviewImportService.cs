using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using VR_Koni.Domain;

namespace VR_Koni.Core.Services
{
    /// <summary>
    /// Admin-facing facade for the Nextcloud review-package import workflow: list the packages
    /// uploaded to the configured share and download one into local storage as a read-only
    /// Downloaded review source.
    ///
    /// It reuses the same public-share URL/credentials configured for the export/upload flow and
    /// delegates listing/downloading and the download → extract → validate → commit pipeline to the
    /// existing transfer infrastructure. A successful download registers the resulting source with
    /// <see cref="IReviewDataSourceService"/>; it does not activate it.
    /// </summary>
    public interface INextcloudReviewImportService
    {
        /// <summary>
        /// Lists the review packages available in the configured Nextcloud folder, one entry per
        /// uploaded data package.
        /// </summary>
        Task<IReadOnlyList<NextcloudReviewPackageEntry>> ListAvailablePackagesAsync(
            CancellationToken ct = default);

        /// <summary>
        /// Downloads, extracts, validates, and registers the selected package, returning the
        /// resulting Downloaded review source. Re-downloading an already imported package does not
        /// create duplicate local entries.
        /// </summary>
        Task<ReviewDataSource> DownloadPackageAsync(
            NextcloudReviewPackageEntry entry,
            IProgress<float> progress = null,
            CancellationToken ct = default);
    }
}
