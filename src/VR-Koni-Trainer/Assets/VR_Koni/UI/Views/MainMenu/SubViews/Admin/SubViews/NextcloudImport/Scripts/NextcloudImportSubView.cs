using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.Domain;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.NextcloudImport.Scripts
{
    public class NextcloudImportSubView : INextcloudImportView
    {
        public event Action OnRetryClicked;
        public event Action<NextcloudReviewPackageEntry> OnDownloadClicked;
        public event Action<NextcloudReviewPackageEntry> OnCancelDownloadClicked;
        public event Action<NextcloudReviewPackageEntry> OnSelectSourceClicked;
        public event Action OnResetSourceClicked;

        private VisualElement loadingContainer;
        private VisualElement errorContainer;
        private VisualElement emptyContainer;
        private VisualElement contentContainer;
        
        private Label errorMessageLabel;
        private Button retryButton;
        private Button resetSourceButton;
        private ListView packageListView;

        private List<NextcloudReviewPackageEntry> currentPackages = new();
        private Dictionary<string, float> downloadProgress = new();
        private Dictionary<string, string> downloadErrors = new();
        private string selectedSourceRemotePath;
        
        // Caching localized strings for dynamic elements
        private readonly LocalizedString downloadLabelLocalized = new() { TableReference = ProjectConstants.StringTableMainMenu, TableEntryReference = "Admin.NextcloudImport.Download" };
        private readonly LocalizedString downloadingLabelLocalized = new() { TableReference = ProjectConstants.StringTableMainMenu, TableEntryReference = "Admin.NextcloudImport.Downloading" };
        private readonly LocalizedString completedLabelLocalized = new() { TableReference = ProjectConstants.StringTableMainMenu, TableEntryReference = "Admin.NextcloudImport.Completed" };
        private readonly LocalizedString dateLabelLocalized = new() { TableReference = ProjectConstants.StringTableMainMenu, TableEntryReference = "Admin.NextcloudImport.Date" };
        private readonly LocalizedString sizeLabelLocalized = new() { TableReference = ProjectConstants.StringTableMainMenu, TableEntryReference = "Admin.NextcloudImport.Size" };
        private readonly LocalizedString errorLabelLocalized = new() { TableReference = ProjectConstants.StringTableMainMenu, TableEntryReference = "Admin.NextcloudImport.ErrorLabel" };
        private readonly LocalizedString selectedLabelLocalized = new() { TableReference = ProjectConstants.StringTableMainMenu, TableEntryReference = "Admin.NextcloudImport.Selected" };
        private readonly LocalizedString selectSourceLabelLocalized = new() { TableReference = ProjectConstants.StringTableMainMenu, TableEntryReference = "Admin.NextcloudImport.SelectSource" };
        private readonly LocalizedString unknownDeviceLabelLocalized = new() { TableReference = ProjectConstants.StringTableMainMenu, TableEntryReference = "Admin.NextcloudImport.UnknownDevice" };

        public void SetupVisualElements(VisualElement root)
        {
            loadingContainer = root.Q<VisualElement>("LoadingContainer");
            errorContainer   = root.Q<VisualElement>("ErrorContainer");
            emptyContainer   = root.Q<VisualElement>("EmptyContainer");
            contentContainer = root.Q<VisualElement>("ContentContainer");

            errorMessageLabel = root.Q<Label>("ErrorMessageLabel");
            retryButton       = root.Q<Button>("RetryButton");
            resetSourceButton = root.Q<Button>("ResetSourceButton");
            packageListView   = root.Q<ListView>("PackageListView");

            retryButton.clicked += () => OnRetryClicked?.Invoke();
            if (resetSourceButton != null)
                resetSourceButton.clicked += () => OnResetSourceClicked?.Invoke();

            SetupListView();
        }

        private void SetupListView()
        {
            packageListView.makeItem = () =>
            {
                VisualElement itemRoot = new VisualElement();
                itemRoot.AddToClassList("package-item");

                VisualElement infoContainer = new VisualElement();
                infoContainer.AddToClassList("package-info-container");

                Label nameLabel = new Label();
                nameLabel.AddToClassList("package-name");
                nameLabel.name = "NameLabel";

                Label detailsLabel = new Label();
                detailsLabel.AddToClassList("package-details");
                detailsLabel.name = "DetailsLabel";

                infoContainer.Add(nameLabel);
                infoContainer.Add(detailsLabel);

                Button actionButton = new Button();
                actionButton.AddToClassList("button");
                actionButton.AddToClassList("download-button");
                actionButton.name = "ActionButton";

                VisualElement buttonIcon = new VisualElement();
                buttonIcon.name = "ButtonIcon";
                buttonIcon.AddToClassList("button-icon");
                actionButton.Add(buttonIcon);

                Label buttonText = new Label();
                buttonText.name = "ButtonText";
                buttonText.AddToClassList("button-text");
                actionButton.Add(buttonText);

                actionButton.clicked += () =>
                {
                    if (actionButton.userData is NextcloudReviewPackageEntry pkg)
                    {
                        if (actionButton.ClassListContains("cancel-button"))
                            OnCancelDownloadClicked?.Invoke(pkg);
                        else if (actionButton.ClassListContains("select-source-button"))
                            OnSelectSourceClicked?.Invoke(pkg);
                        else
                            OnDownloadClicked?.Invoke(pkg);
                    }
                };

                itemRoot.Add(infoContainer);
                itemRoot.Add(actionButton);

                return itemRoot;
            };

            packageListView.bindItem = (element, i) =>
            {
                if (i < 0 || i >= currentPackages.Count) return;
                NextcloudReviewPackageEntry package = currentPackages[i];

                Label nameLabel = element.Q<Label>("NameLabel");
                Label detailsLabel = element.Q<Label>("DetailsLabel");
                Button actionButton = element.Q<Button>("ActionButton");
                Label buttonText = element.Q<Label>("ButtonText");

                actionButton.userData = package;
                actionButton.text = "";

                // The remote file name contains the device-id hash, so never show it directly.
                // The human device name is only known once the package's manifest has been read
                // (i.e. after download); until then, show a neutral placeholder.
                nameLabel.text = string.IsNullOrEmpty(package.DeviceName)
                    ? (unknownDeviceLabelLocalized.GetLocalizedString() ?? "Unknown device")
                    : package.DeviceName;
                
                string dateStr = dateLabelLocalized.GetLocalizedString() ?? "Date";
                string sizeStr = sizeLabelLocalized.GetLocalizedString() ?? "Size";
                detailsLabel.text = $"{dateStr}: {package.UploadedAt:yyyy-MM-dd HH:mm} | {sizeStr}: {FormatBytes(package.FileSizeBytes)}";

                actionButton.RemoveFromClassList("disabled");
                actionButton.RemoveFromClassList("error-button");
                actionButton.RemoveFromClassList("completed-button");
                actionButton.RemoveFromClassList("select-source-button");
                actionButton.RemoveFromClassList("selected-source-button");
                actionButton.RemoveFromClassList("cancel-button");
                actionButton.SetEnabled(true);
                
                if (downloadErrors.TryGetValue(package.RemotePath, out string err))
                {
                    string errorStr = errorLabelLocalized.GetLocalizedString() ?? "Error";
                    buttonText.text = "";
                    actionButton.AddToClassList("error-button");
                    detailsLabel.text += $" | {errorStr}: {err}";
                }
                else if (downloadProgress.TryGetValue(package.RemotePath, out float prog))
                {
                    if (prog >= 1f)
                    {
                        if (package.RemotePath == selectedSourceRemotePath)
                        {
                            buttonText.text = "";
                            actionButton.SetEnabled(false);
                            actionButton.AddToClassList("disabled");
                            actionButton.AddToClassList("selected-source-button");
                        }
                        else
                        {
                            buttonText.text = "";
                            actionButton.SetEnabled(true);
                            actionButton.AddToClassList("select-source-button");
                        }
                    }
                    else
                    {
                        // While downloading, the action button doubles as a cancel control so a
                        // running download can be aborted. Final styling is left to the UXML/USS pass.
                        buttonText.text = $"{Mathf.FloorToInt(prog * 100)}%";
                        actionButton.AddToClassList("cancel-button");
                        actionButton.SetEnabled(true);
                    }
                }
                else
                {
                    buttonText.text = "";
                }
            };

            packageListView.itemsSource = currentPackages;
        }

        public void ShowLoading()
        {
            HideAllStates();
            loadingContainer.style.display = DisplayStyle.Flex;
        }

        public void ShowError(string errorMessage)
        {
            HideAllStates();
            errorMessageLabel.text = errorMessage;
            errorContainer.style.display = DisplayStyle.Flex;
        }

        public void ShowEmpty()
        {
            HideAllStates();
            emptyContainer.style.display = DisplayStyle.Flex;
        }

        public void ShowPackages(IReadOnlyList<NextcloudReviewPackageEntry> packages)
        {
            HideAllStates();
            currentPackages.Clear();
            currentPackages.AddRange(packages);
            
            downloadProgress.Clear();
            downloadErrors.Clear();

            packageListView.RefreshItems();
            contentContainer.style.display = DisplayStyle.Flex;
        }

        public void SetDownloadProgress(NextcloudReviewPackageEntry package, float progress)
        {
            downloadProgress[package.RemotePath] = progress;
            packageListView.RefreshItems();
        }

        public void CompleteDownload(NextcloudReviewPackageEntry package)
        {
            downloadProgress[package.RemotePath] = 1f;
            packageListView.RefreshItems();
        }

        public void FailDownload(NextcloudReviewPackageEntry package, string error)
        {
            downloadProgress.Remove(package.RemotePath);
            downloadErrors[package.RemotePath] = error;
            packageListView.RefreshItems();
        }

        public void ResetDownload(NextcloudReviewPackageEntry package)
        {
            downloadProgress.Remove(package.RemotePath);
            downloadErrors.Remove(package.RemotePath);
            packageListView.RefreshItems();
        }

        public void ShowErrorPopup(string message)
        {
            // TODO frontend
            
            Debug.LogError($"[NextcloudImport] {message}");
        }

        public void SetSelectedSource(string remotePath)
        {
            selectedSourceRemotePath = remotePath;
            packageListView.RefreshItems();
        }

        public void SetResetButtonEnabled(bool isEnabled)
        {
            if (resetSourceButton != null)
                resetSourceButton.SetEnabled(isEnabled);
        }

        private void HideAllStates()
        {
            loadingContainer.style.display = DisplayStyle.None;
            errorContainer.style.display   = DisplayStyle.None;
            emptyContainer.style.display   = DisplayStyle.None;
            contentContainer.style.display = DisplayStyle.None;
        }

        private string FormatBytes(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }
}
