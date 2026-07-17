using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using VR_Koni.Core.Services;
using VR_Koni.Core.UI;
using VR_Koni.Domain;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.NextcloudImport.Scripts
{
    public class NextcloudImportPresenter : PresenterBase<INextcloudImportView>, IDisposable
    {
        // A downloaded source and a remote package are considered the same upload when they share a
        // device id and their upload timestamps differ by less than this tolerance.
        private const double MATCH_TOLERANCE_SECONDS = 1.0;

        private readonly INextcloudReviewImportService importService;
        private readonly IReviewDataSourceService dataSourceService;
        private CancellationTokenSource fetchCts;
        private int fetchGeneration;
        private IReadOnlyList<NextcloudReviewPackageEntry> latestPackages;
        private readonly Dictionary<string, CancellationTokenSource> downloadCts = new();

        public NextcloudImportPresenter(INextcloudReviewImportService importService, IReviewDataSourceService dataSourceService)
        {
            this.importService = importService;
            this.dataSourceService = dataSourceService;
        }

        protected override void OnBind()
        {
            View.OnRetryClicked += HandleRetryClicked;
            View.OnDownloadClicked += HandleDownloadClicked;
            View.OnCancelDownloadClicked += HandleCancelDownloadClicked;

            _ = FetchPackagesAsync();
        }

        protected override void OnUnbind()
        {
            View.OnRetryClicked -= HandleRetryClicked;
            View.OnDownloadClicked -= HandleDownloadClicked;
            View.OnCancelDownloadClicked -= HandleCancelDownloadClicked;

            CancelPendingOperations();
        }

        private void HandleRetryClicked()
        {
            _ = FetchPackagesAsync();
        }

        public void FetchPackages()
        {
            _ = FetchPackagesAsync();
        }

        public void ClearPackages()
        {
            CancelPendingOperations();
            fetchGeneration++; // Invalidate any ongoing fetches
            View.ShowEmpty();
        }

        private async Task FetchPackagesAsync()
        {
            CancelPendingOperations();
            fetchCts = new CancellationTokenSource();
            
            View.ShowLoading();
            int currentGen = ++fetchGeneration;

            try
            {
                IReadOnlyList<NextcloudReviewPackageEntry> packages = 
                    await importService.ListAvailablePackagesAsync(fetchCts.Token);

                if (currentGen != fetchGeneration) return;

                if (packages.Count == 0)
                {
                    View.ShowEmpty();
                }
                else
                {
                    latestPackages = packages;
                    View.ShowPackages(packages);
    
                    List<ReviewDataSource> downloadedSources = dataSourceService.AvailableReviewSources.ToList();

                    foreach (NextcloudReviewPackageEntry package in packages)
                    {
                        ReviewDataSource matchingSource =
                            downloadedSources.FirstOrDefault(source => Matches(source, package));

                        if (matchingSource != null)
                        {
                            if (!string.IsNullOrEmpty(matchingSource.Name))
                            {
                                package.DeviceName = matchingSource.Name;
                            }
                            View.CompleteDownload(package);
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Ignore cancellations
            }
            catch (Exception ex)
            {
                if (currentGen == fetchGeneration)
                {
                    Debug.LogError($"[NextcloudImportPresenter] Failed to fetch packages: {ex.Message}");
                    View.ShowError(ex.Message);
                    View.ShowErrorPopup(ex.Message);
                }
            }
        }

        private async void HandleDownloadClicked(NextcloudReviewPackageEntry package)
        {
            if (downloadCts.ContainsKey(package.RemotePath))
                return;

            CancellationTokenSource cts = new();
            downloadCts[package.RemotePath] = cts;

            // Immediately set progress to 0 so the UI switches to the 'cancel' state
            View.SetDownloadProgress(package, 0f);

            try
            {
                Progress<float> progress = new Progress<float>(p =>
                {
                    View.SetDownloadProgress(package, p);
                });

                ReviewDataSource source = await importService.DownloadPackageAsync(package, progress, cts.Token);

                if (source != null)
                {
                    if (!string.IsNullOrEmpty(source.Name))
                    {
                        package.DeviceName = source.Name;
                    }
                    View.CompleteDownload(package);
                }
                else
                {
                    // Null result means the import was cancelled: reset the row to its idle state
                    View.ResetDownload(package);
                }
            }
            catch (OperationCanceledException)
            {
                View.ResetDownload(package);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[NextcloudImportPresenter] Download failed for {package.RemotePath}: {ex}");
                View.FailDownload(package, ex.Message);
                View.ShowErrorPopup(ex.Message, package);
            }
            finally
            {
                if (downloadCts.TryGetValue(package.RemotePath, out CancellationTokenSource stored) && stored == cts)
                    downloadCts.Remove(package.RemotePath);
                cts.Dispose();
            }
        }

        private void HandleCancelDownloadClicked(NextcloudReviewPackageEntry package)
        {
            if (downloadCts.TryGetValue(package.RemotePath, out CancellationTokenSource cts))
                cts.Cancel();
        }

        private static bool Matches(ReviewDataSource source, NextcloudReviewPackageEntry package)
        {
            return string.Equals(source.DeviceId?.Trim(), package.DeviceId?.Trim(), StringComparison.OrdinalIgnoreCase)
                && source.UploadedAt.HasValue
                && Math.Abs((source.UploadedAt.Value - package.UploadedAt).TotalSeconds) < MATCH_TOLERANCE_SECONDS;
        }

        private void CancelPendingOperations()
        {
            if (fetchCts != null)
            {
                fetchCts.Cancel();
                fetchCts.Dispose();
                fetchCts = null;
            }
            
            foreach (CancellationTokenSource cts in downloadCts.Values)
                cts.Cancel();
        }

        public void Dispose()
        {
            Unbind();
        }
    }
}
