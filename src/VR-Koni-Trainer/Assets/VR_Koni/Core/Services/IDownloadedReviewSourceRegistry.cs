namespace VR_Koni.Core.Services
{
    /// <summary>
    /// Re-registers previously downloaded review sources from local storage on app startup, so they
    /// are available without re-downloading. Registration is idempotent: scanning twice does not
    /// create duplicate entries in <see cref="IReviewDataSourceService"/>.
    /// </summary>
    public interface IDownloadedReviewSourceRegistry
    {
        /// <summary>
        /// Scans the downloaded review-packages root and registers every valid package folder as a
        /// Downloaded review source. Invalid or incomplete folders are skipped.
        /// </summary>
        void RescanAndRegisterAll();
    }
}
