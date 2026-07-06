using System;
using System.IO;
using UnityEngine;
using VR_Koni.Core;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
using VR_Koni.Features.DataTransfer.Data.Import;

namespace VR_Koni.Infrastructure.Services
{
    /// <summary>
    /// Scans <see cref="AppPaths.ReviewSourcesRoot"/> on startup and re-registers every valid
    /// downloaded package as a read-only review source, so imports survive app restarts without
    /// re-downloading. Uses the same validator and source factory as the import pipeline.
    /// </summary>
    public class DownloadedReviewSourceRegistry : IDownloadedReviewSourceRegistry
    {
        private readonly IReviewDataSourceService reviewDataSourceService;
        private readonly IReviewPackageManifestSerializer manifestSerializer;
        private readonly IReviewPackageValidator validator;
        private readonly string reviewSourcesRoot;

        public DownloadedReviewSourceRegistry(
            IReviewDataSourceService reviewDataSourceService,
            IReviewPackageManifestSerializer manifestSerializer,
            IReviewPackageValidator validator,
            string reviewSourcesRoot)
        {
            this.reviewDataSourceService = reviewDataSourceService;
            this.manifestSerializer = manifestSerializer;
            this.validator = validator;
            this.reviewSourcesRoot = reviewSourcesRoot;
        }

        /// <inheritdoc/>
        public void RescanAndRegisterAll()
        {
            if (string.IsNullOrEmpty(reviewSourcesRoot))
                return;

            if (!Directory.Exists(reviewSourcesRoot))
            {
                Directory.CreateDirectory(reviewSourcesRoot);
            }

            foreach (string packageDirectory in Directory.GetDirectories(reviewSourcesRoot))
            {
                try
                {
                    TryRegister(packageDirectory);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning(
                        $"Skipping review package '{packageDirectory}' during rescan: {ex.Message}");
                }
            }
        }

        private void TryRegister(string packageDirectory)
        {
            bool hasManifest = manifestSerializer.TryRead(
                Path.Combine(packageDirectory, ReviewPackageContract.MANIFEST_FILE_NAME),
                out ReviewPackageManifest manifest);

            string dbFileName = hasManifest && !string.IsNullOrEmpty(manifest.DbFileName)
                ? manifest.DbFileName
                : ReviewPackageContract.DEFAULT_DB_FILE_NAME;
            string surgeriesFolderName = hasManifest && !string.IsNullOrEmpty(manifest.SurgeriesFolderName)
                ? manifest.SurgeriesFolderName
                : ReviewPackageContract.DEFAULT_SURGERIES_FOLDER_NAME;

            ReviewPackageValidationResult validation =
                validator.Validate(packageDirectory, dbFileName, surgeriesFolderName);

            if (!validation.IsValid)
            {
                Debug.LogWarning(
                    $"Skipping invalid review package '{packageDirectory}': {validation.ErrorMessageKey}");
                return;
            }

            ReviewDataSource source = ReviewDataSourceFactory.CreateDownloaded(
                packageDirectory,
                hasManifest ? manifest : null,
                Path.GetFileName(packageDirectory),
                null);

            // RegisterReviewSource de-duplicates by FilePath, so a re-scan never adds duplicates.
            reviewDataSourceService.RegisterReviewSource(source);
        }
    }
}
