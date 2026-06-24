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

        public NextcloudImportPresenter(INextcloudReviewImportService importService, IReviewDataSourceService dataSourceService)
        {
            this.importService = importService;
            this.dataSourceService = dataSourceService;
        }

        protected override void OnBind()
        {
            View.OnRetryClicked += HandleRetryClicked;
            View.OnDownloadClicked += HandleDownloadClicked;

            _ = FetchPackagesAsync();
        }

        protected override void OnUnbind()
        {
            View.OnRetryClicked -= HandleRetryClicked;
            View.OnDownloadClicked -= HandleDownloadClicked;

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
                    View.ShowPackages(packages);
    
                    List<ReviewDataSource> downloadedSources = dataSourceService.AvailableReviewSources.ToList();

                    foreach (var package in packages)
                    {
                        bool isAlreadyDownloaded = downloadedSources.Any(source => 
                                                                             string.Equals(source.DeviceId?.Trim(), package.DeviceId?.Trim(), StringComparison.OrdinalIgnoreCase) && 
                                                                             source.UploadedAt.HasValue && Math.Abs((source.UploadedAt.Value - package.UploadedAt).TotalSeconds) < 1.0
                                                                        );

                        if (isAlreadyDownloaded)
                        {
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
                    View.CompleteDownload(package);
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
