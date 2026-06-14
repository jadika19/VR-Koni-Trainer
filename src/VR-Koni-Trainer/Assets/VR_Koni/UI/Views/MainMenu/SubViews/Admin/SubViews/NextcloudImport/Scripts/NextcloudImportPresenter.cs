using System;
using System.Collections.Generic;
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
        private CancellationTokenSource fetchCts;
        private bool isFetching = false;

        public NextcloudImportPresenter(INextcloudReviewImportService importService)
        {
            this.importService = importService;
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

        private async Task FetchPackagesAsync()
        {
            if (isFetching) return;

            CancelPendingOperations();
            fetchCts = new CancellationTokenSource();
            
            View.ShowLoading();
            isFetching = true;

            try
            {
                IReadOnlyList<NextcloudReviewPackageEntry> packages = 
                    await importService.ListAvailablePackagesAsync(fetchCts.Token);

                if (packages.Count == 0)
                {
                    View.ShowEmpty();
                }
                else
                {
                    View.ShowPackages(packages);
                }
            }
            catch (OperationCanceledException)
            {
                // Ignore cancellations
            }
            catch (Exception ex)
            {
                Debug.LogError($"[NextcloudImportPresenter] Failed to fetch packages: {ex.Message}");
                View.ShowError(ex.Message);
            }
            finally
            {
                isFetching = false;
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
