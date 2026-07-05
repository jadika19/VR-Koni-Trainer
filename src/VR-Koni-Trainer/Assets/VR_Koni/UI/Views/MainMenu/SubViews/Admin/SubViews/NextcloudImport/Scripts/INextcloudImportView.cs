using System;
using System.Collections.Generic;
using VR_Koni.Core.UI;
using VR_Koni.Domain;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.NextcloudImport.Scripts
{
    public interface INextcloudImportView
    {
        event Action OnRetryClicked;
        event Action<NextcloudReviewPackageEntry> OnDownloadClicked;
        event Action<NextcloudReviewPackageEntry> OnCancelDownloadClicked;
        event Action<NextcloudReviewPackageEntry> OnSelectSourceClicked;
        event Action OnResetSourceClicked;

        void SetResetButtonEnabled(bool isEnabled);
        void SetSelectedSource(string remotePath);

        void ShowLoading();
        void ShowError(string errorMessage);
        void ShowErrorPopup(string message);
        void ShowEmpty();
        void ShowPackages(IReadOnlyList<NextcloudReviewPackageEntry> packages);
        void SetDownloadProgress(NextcloudReviewPackageEntry package, float progress);
        void CompleteDownload(NextcloudReviewPackageEntry package);
        void FailDownload(NextcloudReviewPackageEntry package, string error);
        void ResetDownload(NextcloudReviewPackageEntry package);
    }
}
