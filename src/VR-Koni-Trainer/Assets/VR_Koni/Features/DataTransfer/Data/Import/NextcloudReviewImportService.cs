using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using VR_Koni.Core;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
using VR_Koni.Features.DataTransfer.Providers.Nextcloud;

namespace VR_Koni.Features.DataTransfer.Data.Import
{
    /// <summary>
    /// Default <see cref="INextcloudReviewImportService"/>. Configures the Nextcloud download provider
    /// from the public-share URL persisted by the export/upload flow, lists/maps available packages,
    /// and runs the import pipeline, registering the result as a read-only Downloaded review source.
    ///
    /// Note: per the architecture's layer rules this concrete service lives in the DataTransfer
    /// feature (not Infrastructure) because it depends on the feature-local download provider and
    /// import orchestrator; the interface it implements lives in Core.
    /// </summary>
    public class NextcloudReviewImportService : INextcloudReviewImportService
    {
        private readonly NextcloudPublicShareDownloadProvider downloadProvider;
        private readonly IImportOrchestrator importOrchestrator;
        private readonly IReviewDataSourceService reviewDataSourceService;
        private readonly ISessionService sessionService;

        public NextcloudReviewImportService(
            NextcloudPublicShareDownloadProvider downloadProvider,
            IImportOrchestrator importOrchestrator,
            IReviewDataSourceService reviewDataSourceService,
            ISessionService sessionService)
        {
            this.downloadProvider = downloadProvider;
            this.importOrchestrator = importOrchestrator;
            this.reviewDataSourceService = reviewDataSourceService;
            this.sessionService = sessionService;
        }

        /// <inheritdoc/>
        public async Task<IReadOnlyList<NextcloudReviewPackageEntry>> ListAvailablePackagesAsync(
            CancellationToken ct = default)
        {
            if (!ConfigureProvider())
                return Array.Empty<NextcloudReviewPackageEntry>();

            DownloadListResult listResult = await downloadProvider.ListPackagesAsync(ct);
            if (!listResult.Success)
            {
                Debug.LogWarning($"Listing review packages failed: {listResult.Code} {listResult.DetailMessage}");
                return Array.Empty<NextcloudReviewPackageEntry>();
            }

            List<NextcloudReviewPackageEntry> entries = new(listResult.Packages.Count);
            foreach (RemotePackageInfo package in listResult.Packages)
                entries.Add(ToEntry(package));

            return entries;
        }

        /// <inheritdoc/>
        public async Task<ReviewDataSource> DownloadPackageAsync(
            NextcloudReviewPackageEntry entry,
            IProgress<float> progress = null,
            CancellationToken ct = default)
        {
            if (entry == null)
                throw new ArgumentNullException(nameof(entry));

            if (!ConfigureProvider())
                throw new InvalidOperationException("Nextcloud download provider is not configured.");

            RemotePackageInfo package = new(entry.RemotePath, entry.FileSizeBytes, entry.UploadedAt);

            IProgress<ImportProgress> importProgress = progress == null
                ? null
                : new Progress<ImportProgress>(p => progress.Report(p.Percent / 100f));

            ImportResult result = await importOrchestrator.ImportAsync(
                downloadProvider, package, importProgress, ct);

            if (result.IsCancelled)
                return null;

            if (!result.Success)
                throw new InvalidOperationException(result.ErrorMessage ?? result.ErrorMessageKey);

            // RegisterReviewSource de-duplicates by FilePath, so re-importing the same package keeps
            // a single entry in AvailableReviewSources.
            reviewDataSourceService.RegisterReviewSource(result.Source);
            return result.Source;
        }

        private bool ConfigureProvider()
        {
            string nextcloudUrl = sessionService.CurrentUser?.Preferences?.NextcloudUrl;
            ParsedNextcloudUrl parsedUrl = NextcloudPublicShareUrlParser.Parse(nextcloudUrl);
            downloadProvider.Configure(parsedUrl);
            return downloadProvider.IsReady;
        }

        private static NextcloudReviewPackageEntry ToEntry(RemotePackageInfo package)
        {
            bool parsed = ReviewPackageFileName.TryParse(
                package.FileName, out string deviceId, out DateTime uploadedAt);

            return new NextcloudReviewPackageEntry
            {
                RemotePath = package.FileName,
                DeviceId = parsed ? deviceId : "",
                DeviceName = parsed ? deviceId : "",
                UploadedAt = parsed ? uploadedAt : package.LastModifiedUtc,
                FileSizeBytes = package.SizeBytes
            };
        }
    }
}
