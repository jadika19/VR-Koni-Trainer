using System;
using System.Threading;
using System.Threading.Tasks;

namespace VR_Koni.Features.DataTransfer.Data.Import
{
    /// <summary>
    /// Orchestrates the review-package import pipeline:
    /// download → extract → validate → commit into the review-packages directory.
    ///
    /// Returns the resulting ReviewDataSource; it does NOT register or activate the source.
    /// </summary>
    public interface IImportOrchestrator
    {
        /// <summary>
        /// Runs the full import pipeline for the given remote package.
        /// Reports overall progress (0–100%) across all steps.
        /// </summary>
        Task<ImportResult> ImportAsync(
            IDownloadProvider provider,
            RemotePackageInfo package,
            IProgress<ImportProgress> progress = null,
            CancellationToken ct = default);
    }
}
