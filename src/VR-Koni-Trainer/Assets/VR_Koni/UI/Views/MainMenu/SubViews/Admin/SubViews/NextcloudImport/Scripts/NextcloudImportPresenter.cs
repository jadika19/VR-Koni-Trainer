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
        private readonly INextcloudReviewImportService importService;
        private readonly IReviewDataSourceService dataSourceService;
        private CancellationTokenSource fetchCts;
        private int fetchGeneration;
        private IReadOnlyList<NextcloudReviewPackageEntry> latestPackages;

        public NextcloudImportPresenter(INextcloudReviewImportService importService, IReviewDataSourceService dataSourceService)
        {
            this.importService = importService;
            this.dataSourceService = dataSourceService;
        }

        protected override void OnBind()
        {
            View.OnRetryClicked += HandleRetryClicked;
            View.OnDownloadClicked += HandleDownloadClicked;
            View.OnSelectSourceClicked += HandleSelectSourceClicked;
            View.OnResetSourceClicked += HandleResetSourceClicked;

            dataSourceService.OnCurrentReviewSourceChanged += OnCurrentReviewSourceChanged;

            _ = FetchPackagesAsync();
            UpdateUIStateForCurrentSource();
        }

        protected override void OnUnbind()
        {
            View.OnRetryClicked -= HandleRetryClicked;
            View.OnDownloadClicked -= HandleDownloadClicked;
            View.OnSelectSourceClicked -= HandleSelectSourceClicked;
            View.OnResetSourceClicked -= HandleResetSourceClicked;

            dataSourceService.OnCurrentReviewSourceChanged -= OnCurrentReviewSourceChanged;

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

                    foreach (var package in packages)
                    {
                        ReviewDataSource matchingSource = downloadedSources.FirstOrDefault(source => 
                                                                             string.Equals(source.DeviceId?.Trim(), package.DeviceId?.Trim(), StringComparison.OrdinalIgnoreCase) && 
                                                                             source.UploadedAt.HasValue && Math.Abs((source.UploadedAt.Value - package.UploadedAt).TotalSeconds) < 1.0
                                                                        );

                        if (matchingSource != null)
                        {
                            if (!string.IsNullOrEmpty(matchingSource.Name))
                            {
                                package.DeviceName = matchingSource.Name;
                            }
                            View.CompleteDownload(package);
                        }
                    }

                    UpdateUIStateForCurrentSource();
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
                }
            }
        }

        private async void HandleDownloadClicked(NextcloudReviewPackageEntry package)
        {
            try
            {
                Progress<float> progress = new Progress<float>(p => 
                {
                    View.SetDownloadProgress(package, p);
                });

                ReviewDataSource source = await importService.DownloadPackageAsync(package, progress, CancellationToken.None);
                
                if (source != null)
                {
                    if (!string.IsNullOrEmpty(source.Name))
                    {
                        package.DeviceName = source.Name;
                    }
                    View.CompleteDownload(package);
                    UpdateUIStateForCurrentSource();
                }
                else
                {
                    View.FailDownload(package, "Download cancelled or failed.");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[NextcloudImportPresenter] Download failed for {package.RemotePath}: {ex}");
                View.FailDownload(package, ex.Message);
            }
        }

        private void HandleSelectSourceClicked(NextcloudReviewPackageEntry package)
        {
            List<ReviewDataSource> downloadedSources = dataSourceService.AvailableReviewSources.ToList();
            ReviewDataSource matchingSource = downloadedSources.FirstOrDefault(source => 
                string.Equals(source.DeviceId?.Trim(), package.DeviceId?.Trim(), StringComparison.OrdinalIgnoreCase) && 
                source.UploadedAt.HasValue && Math.Abs((source.UploadedAt.Value - package.UploadedAt).TotalSeconds) < 1.0);

            if (matchingSource != null)
            {
                dataSourceService.SetCurrentReviewSource(matchingSource);
            }
        }

        private void HandleResetSourceClicked()
        {
            ReviewDataSource liveSource = dataSourceService.AvailableReviewSources.FirstOrDefault(s => s.SourceType == ReviewDataSourceType.Live);
            if (liveSource != null)
            {
                dataSourceService.SetCurrentReviewSource(liveSource);
            }
        }

        private void OnCurrentReviewSourceChanged(ReviewDataSource source)
        {
            UpdateUIStateForCurrentSource();
        }

        private void UpdateUIStateForCurrentSource()
        {
            ReviewDataSource current = dataSourceService.CurrentReviewSource;
            View.SetResetButtonEnabled(current != null && current.SourceType != ReviewDataSourceType.Live);

            if (latestPackages == null || current == null)
            {
                View.SetSelectedSource(null);
                return;
            }

            var matchingPackage = latestPackages.FirstOrDefault(package =>
                string.Equals(current.DeviceId?.Trim(), package.DeviceId?.Trim(), StringComparison.OrdinalIgnoreCase) && 
                current.UploadedAt.HasValue && Math.Abs((current.UploadedAt.Value - package.UploadedAt).TotalSeconds) < 1.0);

            View.SetSelectedSource(matchingPackage?.RemotePath);
        }

        private void CancelPendingOperations()
        {
            if (fetchCts != null)
            {
                fetchCts.Cancel();
                fetchCts.Dispose();
                fetchCts = null;
            }
        }

        public void Dispose()
        {
            Unbind();
        }
    }
}
