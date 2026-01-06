using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts;
using VR_Koni.UI.Common.Scripts.Popup;
using VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.PatientSelection.Scripts;
using VR_Koni.UserData;
using VR_Koni.UserData.Export;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Admin.Scripts
{
    public class MainMenuAdminView : IMainMenuView
    {
        public LocalizedString ViewName => new()
        {
            TableReference = "UIToolkitStringTableCollection",
            TableEntryReference = "MainMenuAdminViewName"
        };

        public VisualElement RootElement { get; private set; }

        // --- EXPORT Section ---
        private Button exportStatisticsButton;
        private Toggle adminConfirmToggle;

        // --- UPLOAD Section ---
        private DropdownField providerDropdown;
        private VisualElement providerFieldsContainer;
        private Button uploadButton;
        private Label statusLabel;
        private ProgressBar progressBar;

        // Upload management
        private readonly Dictionary<string, IUploadProvider> availableProviders = new();
        private IUploadProvider currentProvider;
        private UploadManager uploadManager;
        private CancellationTokenSource uploadCancellationTokenSource;

        // Localization - Export Popups
        private LocalizedString popupHeaderLocalized;
        private LocalizedString popupDescriptionLocalized;
        private LocalizedString popupLeftButtonText;
        private LocalizedString popupRightButtonText;
        private LocalizedString popupSuccessHeaderLocalized;
        private LocalizedString popupSuccessBodyLocalized;
        private LocalizedString popupCancelHeaderLocalized;
        private LocalizedString popupCancelBodyLocalized;
        private LocalizedString popupSuccessButtonLocalized;

        // Localization - Upload Status Messages (dynamic content)
        private LocalizedString uploadStatusExportingDataLocalized;
        private LocalizedString uploadStatusPreparingDataLocalized;
        private LocalizedString uploadStatusCreatingZipLocalized;
        private LocalizedString uploadStatusUploadingLocalized;
        private LocalizedString popupUploadHeaderLocalized;
        private LocalizedString popupUploadDescriptionLocalized;
        private LocalizedString popupUploadLeftButtonText;
        private LocalizedString popupUploadRightButtonText;
        private LocalizedString popupUploadSuccessHeaderLocalized;
        private LocalizedString popupUploadSuccessBodyLocalized;
        private LocalizedString popupUploadCancelHeaderLocalized;
        private LocalizedString popupUploadCancelBodyLocalized;
        private LocalizedString popupUploadSuccessButtonLocalized;
        private LocalizedString popupProcessingHeaderLocalized;
        private LocalizedString popupProcessingDescriptionLocalized;
        private LocalizedString cancelButtonLocalized;
        private LocalizedString statusLabelLocalized;

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            
            // --- Initialize Upload Manager ---
            uploadManager = new UploadManager();

            // --- EXPORT Elements ---
            exportStatisticsButton = rootElement.Q<Button>("ExportStatisticsButton");
            adminConfirmToggle = rootElement.Q<Toggle>("AdminConfirmToggle");
            
            // --- UPLOAD Elements ---
            providerDropdown = rootElement.Q<DropdownField>("ProviderDropdown");
            providerFieldsContainer = rootElement.Q<VisualElement>("ProviderFieldsContainer");
            uploadButton = rootElement.Q<Button>("UploadButton");
            statusLabel = rootElement.Q<Label>("StatusLabel");
            progressBar = rootElement.Q<ProgressBar>("UploadProgressBar");
            

            // Initialize upload UI state
            if (uploadButton != null)
                uploadButton.SetEnabled(false);

            if (progressBar != null)
                progressBar.style.display = DisplayStyle.None;

            // --- Register Providers ---
            RegisterProviders();

            // --- Configure Dropdown ---
            if (providerDropdown != null)
            {
                providerDropdown.choices = new List<string>(availableProviders.Keys);
                providerDropdown.RegisterValueChangedCallback(OnProviderChanged);
            }
            // --- Setup Patient Selection --- //
            SetupPatientTab();
            
            // --- Setup Localization ---
            SetupLocalization();
        }

        public void SubscribeToEvents()
        {
            if (exportStatisticsButton != null)
                exportStatisticsButton.clicked += ShowExportConfirmationPopup;

            if (uploadButton != null)
                uploadButton.clicked += OnUploadClicked;
        }

        public void UnsubscribeFromEvents()
        {
            if (exportStatisticsButton != null)
                exportStatisticsButton.clicked -= ShowExportConfirmationPopup;

            if (uploadButton != null)
                uploadButton.clicked -= OnUploadClicked;

            // Cleanup current provider
            if (currentProvider != null)
            {
                currentProvider.OnReadyStateChanged -= OnProviderReadyStateChanged;
                currentProvider.Cleanup();
            }
        }

        public void ResetViewSelections() 
        {
            if (providerDropdown != null)
                providerDropdown.value = null;

            if (providerFieldsContainer != null)
                providerFieldsContainer.Clear();

            if (uploadButton != null)
                uploadButton.SetEnabled(false);

            if (statusLabel != null)
                statusLabel.text = "";

            if (progressBar != null)
                progressBar.style.display = DisplayStyle.None;

            // Cleanup current provider
            if (currentProvider != null)
            {
                currentProvider.OnReadyStateChanged -= OnProviderReadyStateChanged;
                currentProvider.Cleanup();
                currentProvider = null;
            }
        }
        
        #region Export Statistics
        private void ShowExportConfirmationPopup()
        {
            PopupScreenManager.Instance.ShowStandardPopup(
                headerLocalized: popupHeaderLocalized,
                descriptionLocalized: popupDescriptionLocalized,
                leftButtonTextLocalized: popupLeftButtonText,
                actionLeft: () => {},
                rightButtonTextLocalized: popupRightButtonText,
                actionRight: OnConfirmExport
            );
        }

        private async void OnConfirmExport()
        {
            ExportExcel exportExcel = new ExportExcel();
            bool exportSuccessful = await exportExcel.InitializeExcelExport();

            if (!exportSuccessful)
            {
                PopupScreenManager.Instance.ShowStandardPopup(
                                                              headerLocalized: popupCancelHeaderLocalized,
                                                              descriptionLocalized: popupCancelBodyLocalized,
                                                              leftButtonTextLocalized: popupSuccessButtonLocalized,
                                                              actionLeft: () => { }
                                                             );
                return;
            }
            PopupScreenManager.Instance.ShowStandardPopup(
                                                          headerLocalized: popupSuccessHeaderLocalized,
                                                          descriptionLocalized: popupSuccessBodyLocalized,
                                                          leftButtonTextLocalized: popupSuccessButtonLocalized,
                                                          actionLeft: () => { }
                                                         );
        }
    #endregion
        
        #region Upload Management
        private void ShowUploadConfirmationPopup()
        {
            PopupScreenManager.Instance.ShowStandardPopup(
                                             popupUploadHeaderLocalized,
                                             popupUploadDescriptionLocalized,
                                             popupUploadLeftButtonText,
                                             () => {},
                                             popupUploadRightButtonText,
                                             OnConfirmUpload
                                            );
        }
        private void RegisterProviders()
        {
            // Register all available providers
            NextcloudPublicShareProvider nextcloudProvider = new();
            availableProviders.Add(nextcloudProvider.DisplayName, nextcloudProvider);
        }

        private void OnProviderChanged(ChangeEvent<string> evt)
        {
            // Cleanup previous provider
            if (currentProvider != null)
            {
                currentProvider.OnReadyStateChanged -= OnProviderReadyStateChanged;
                currentProvider.Cleanup();
            }

            // Clear container and disable upload button
            providerFieldsContainer?.Clear();
            currentProvider = null;

            if (uploadButton != null)
                uploadButton.SetEnabled(false);

            if (statusLabel != null)
                statusLabel.text = "";

            // If no provider selected, return
            if (string.IsNullOrEmpty(evt.newValue))
                return;

            // Initialize new provider
            if (availableProviders.TryGetValue(evt.newValue, out IUploadProvider provider))
            {
                currentProvider = provider;
                currentProvider.OnReadyStateChanged += OnProviderReadyStateChanged;
                currentProvider.Initialize(providerFieldsContainer);

                // Update button state based on initial ready state
                if (uploadButton != null)
                    uploadButton.SetEnabled(currentProvider.IsReady);
            }
        }

        private void OnProviderReadyStateChanged(bool isReady)
        {
            if (uploadButton != null)
            {
                if (isReady)
                    UpdateStatusLocalized(statusLabelLocalized, false);
                else
                    UpdateStatus("", false);

                uploadButton.SetEnabled(isReady);
            }
        }

        private void OnUploadClicked()
        {
            if (currentProvider == null)
            {
                UpdateStatus("No provider selected", true);
                return;
            }

            if (!currentProvider.IsReady)
            {
                UpdateStatus("Provider is not ready", true);
                return;
            }

            ShowUploadConfirmationPopup();
        }

        private async void OnConfirmUpload()
        {
                // Create cancellation token source for this upload
                uploadCancellationTokenSource = new CancellationTokenSource();
                CancellationToken cancellationToken = uploadCancellationTokenSource.Token;

                try
                {
                    // Disable UI during upload
                    if (uploadButton != null)
                        uploadButton.SetEnabled(false);

                    if (providerDropdown != null)
                        providerDropdown.SetEnabled(false);

                    // Show popup with progress bar and cancel button
                    PopupScreenManager.Instance.ShowWithProgress(
                        popupProcessingHeaderLocalized,
                        popupProcessingDescriptionLocalized,
                        cancelButtonLocalized,
                        () =>
                        {
                            // Cancel button clicked - cancel the upload
                            uploadCancellationTokenSource?.Cancel();
                            PopupScreenManager.Instance.Hide();
                            UpdateStatus("Upload cancelled", true);
                        }
                    );
                    // Step 1: Export Excel file
                    PopupScreenManager.Instance.UpdateProgress(0, uploadStatusExportingDataLocalized.GetLocalizedString());
                    
                    cancellationToken.ThrowIfCancellationRequested();
                    
                    string excelFilePath = await ExportExcelToTempAsync();

                    if (string.IsNullOrEmpty(excelFilePath))
                    {
                        PopupScreenManager.Instance.Hide();
                        UpdateStatus("Failed to export Excel file", true);
                        return;
                    }

                    cancellationToken.ThrowIfCancellationRequested();

                    // Step 2: Prepare files for upload
                    PopupScreenManager.Instance.UpdateProgress(10, uploadStatusPreparingDataLocalized.GetLocalizedString());
                    
                    cancellationToken.ThrowIfCancellationRequested();
                    
                    uploadManager.ClearFiles();
                    uploadManager.AddFile(excelFilePath);
                    uploadManager.AddFile(DataManager.dbPath);
                    uploadManager.AddFolder(DataManager.surgeryDataPath);
                    await DataManager.Instance.PrepareForUpload();

                    // Step 3: Create zip file
                    PopupScreenManager.Instance.UpdateProgress(20, uploadStatusCreatingZipLocalized.GetLocalizedString());

                    cancellationToken.ThrowIfCancellationRequested();

                    Progress<float> zipProgress = new(value =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        float progressValue = 20 + (value * 30); // 20% to 50%
                        PopupScreenManager.Instance.UpdateProgress(progressValue, uploadStatusCreatingZipLocalized.GetLocalizedString());
                    });

                    string zipPath = await uploadManager.CreateZipAsync(zipProgress);

                    cancellationToken.ThrowIfCancellationRequested();

                    // Step 4: Upload
                    PopupScreenManager.Instance.UpdateProgress(50, uploadStatusUploadingLocalized.GetLocalizedString());

                    cancellationToken.ThrowIfCancellationRequested();

                    Progress<float> uploadProgress = new(value =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        float progressValue = 50 + (value * 50); // 50% to 100%
                        PopupScreenManager.Instance.UpdateProgress(progressValue, uploadStatusUploadingLocalized.GetLocalizedString());
                    });

                    UploadResult result = await currentProvider.UploadAsync(zipPath, uploadProgress);
                    
                    cancellationToken.ThrowIfCancellationRequested();
                    
                    // Step 5: Show popup based on upload result
                    PopupScreenManager.Instance.Hide();
                    
                    if (result.Success)
                    {
                        PopupScreenManager.Instance.ShowStandardPopup(
                            popupUploadSuccessHeaderLocalized,
                            popupUploadSuccessBodyLocalized,
                            popupUploadSuccessButtonLocalized,
                            () => {}
                        );

                        UpdateStatus(result.Message, false);

                        if (!string.IsNullOrEmpty(result.UploadUrl))
                            Debug.Log($"Upload URL: {result.UploadUrl}");
                    }
                    else
                    {
                        PopupScreenManager.Instance.ShowStandardPopup(
                            popupUploadCancelHeaderLocalized,
                            popupUploadCancelBodyLocalized,
                            popupUploadSuccessButtonLocalized,
                            () => {}
                        );

                        UpdateStatus(result.Message, true);
                    }

                    // Cleanup temporary files
                    uploadManager.CleanupTempFiles();

                    // Delete temporary Excel file
                    if (!string.IsNullOrEmpty(excelFilePath) && File.Exists(excelFilePath))
                    {
                        try
                        {
                            File.Delete(excelFilePath);
                            Debug.Log($"Deleted temporary Excel file: {excelFilePath}");
                        }
                        catch (Exception ex)
                        {
                            Debug.LogWarning($"Could not delete temporary Excel file: {ex.Message}");
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    // Upload was canceled
                    PopupScreenManager.Instance.Hide();
                    UpdateStatus("Upload cancelled", true);
                    
                    // Cleanup on cancel
                    uploadManager?.CleanupTempFiles();
                }
                catch (Exception ex)
                {
                    PopupScreenManager.Instance.Hide();
                    UpdateStatus($"Upload error: {ex.Message}", true);
                    Debug.LogError($"Upload error: {ex}");
                }
                finally
                {
                    // Dispose cancellation token source
                    uploadCancellationTokenSource?.Dispose();
                    uploadCancellationTokenSource = null;

                    // Re-enable UI
                    if (providerDropdown != null)
                        providerDropdown.SetEnabled(true);

                    if (uploadButton != null)
                        uploadButton.SetEnabled(currentProvider?.IsReady ?? false);
                }
            }

        /// <summary>
        /// Exports Excel file to temporary directory and returns the file path
        /// </summary>
        private async Task<string> ExportExcelToTempAsync()
        {
            try
            {
                ExportExcel exportExcel = new();

                // Export to persistent data path
                string targetDirectory = Application.persistentDataPath;
                bool exportSuccessful = await exportExcel.InitializeExcelExport(targetDirectory);

                if (!exportSuccessful)
                {
                    Debug.LogError("Excel export failed");
                    return null;
                }

                // Find the most recently created Excel file
                string[] excelFiles = Directory.GetFiles(targetDirectory, "KoniExport__*.xlsx");
                if (excelFiles.Length == 0)
                {
                    Debug.LogError("No Excel file found after export");
                    return null;
                }

                // Get the most recent file
                string mostRecentFile = excelFiles[0];
                DateTime mostRecentTime = File.GetCreationTime(mostRecentFile);

                foreach (string file in excelFiles)
                {
                    DateTime fileTime = File.GetCreationTime(file);
                    if (fileTime > mostRecentTime)
                    {
                        mostRecentTime = fileTime;
                        mostRecentFile = file;
                    }
                }

                Debug.Log($"Excel file exported to: {mostRecentFile}");
                return mostRecentFile;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error exporting Excel file: {ex}");
                return null;
            }
        }

        private void UpdateStatus(string message, bool isError)
        {
            if (statusLabel != null)
            {
                statusLabel.text = message;
                statusLabel.style.color = isError ? Color.red : Color.white;
            }

            Debug.Log($"Upload Status: {message}");
        }

        private void UpdateStatusLocalized(LocalizedString localizedString, bool isError)
        {
            if (statusLabel != null)
            {
                statusLabel.text = localizedString.GetLocalizedString() ?? "Missing Translation";
                statusLabel.style.color = isError ? Color.red : Color.white;
            }
        }

        #endregion
        
        #region Localization
        
        private void SetupPatientTab()
        {
            VisualElement patientRoot =
                RootElement.Q<VisualElement>("MainMenuAdminSubViewPatientSelectionSubView");

            if (patientRoot == null)
            {
                Debug.LogError("PatientSelection Root not found");
                return;
            }

            PatientSelectionSubView patientSubView = new PatientSelectionSubView();
            patientSubView.SetupVisualElements(patientRoot);
        }

        private void SetupLocalization()
        {
            // Export popup localization
            popupHeaderLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupHeader"
            };
            popupDescriptionLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupWarning"
            };
            popupLeftButtonText = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupLeftButtonText"
            };
            popupRightButtonText = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupRightButtonText"
            };
            popupSuccessHeaderLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupSuccsessHeader"
            };
            popupSuccessBodyLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupSuccsessBody"
            };
            popupCancelHeaderLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupCancelHeader"
            };
            popupCancelBodyLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupCancelBody"
            };
            popupSuccessButtonLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupSuccsessButton"
            };

            // Upload status localization (for dynamic messages during upload process)
            uploadStatusExportingDataLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewUploadStatusExportingData"
            };
            uploadStatusPreparingDataLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewUploadStatusPreparingData"
            };
            uploadStatusCreatingZipLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewUploadStatusCreatingZip"
            };
            uploadStatusUploadingLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewUploadStatusUploading"
            };
             popupUploadHeaderLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewUploadPopupHeader"
            };
            popupUploadDescriptionLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewUploadPopupWarning"
            };
            popupUploadLeftButtonText = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewUploadPopupLeftButtonText"
            };
            popupUploadRightButtonText = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewUploadPopupRightButtonText"
            };
            popupUploadSuccessHeaderLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewUploadPopupSuccsessHeader"
            };
            popupUploadSuccessBodyLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewUploadPopupSuccsessBody"
            };
            popupUploadCancelHeaderLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewUploadPopupCancelHeader"
            };
            popupUploadCancelBodyLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewUploadPopupCancelBody"
            };
            popupUploadSuccessButtonLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewUploadPopupSuccsessButton"
            };
            popupProcessingHeaderLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewUploadProcessingHeader"
            };
            popupProcessingDescriptionLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewUploadProcessingDescription"
            };
            cancelButtonLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "Cancel"
            };
            statusLabelLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewUploadText"
            };
        }

        #endregion
    }
}
