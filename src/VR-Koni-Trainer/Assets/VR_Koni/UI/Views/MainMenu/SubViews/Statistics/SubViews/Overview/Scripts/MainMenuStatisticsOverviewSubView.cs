using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;
using VR_Koni.GUI;
using VR_Koni.UI.Common.Scripts.Components.Charts;
using VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts;
using VR_Koni.Domain;
using VR_Koni.UserData;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Overview.Scripts
{
    public class MainMenuStatisticsOverviewSubView : IMainMenuView
    {
        public LocalizedString ViewName => new LocalizedString
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuStatisticsViewOverviewSubViewShowAllSurgeries"
        };

        public VisualElement RootElement { get; private set; }
        private ScrollView scrollView;
        private DropdownField surgerySelector;
        private List<Surgery> allSurgeries = new();
        private Button sortButton;
        private Image sortIcon;
        private bool sortDescending = true;
        private Sprite sortDownSprite;
        private Sprite sortUpSprite;
        private Label dateLabel;


        private readonly string[] surgeryDropdownKeys = new[]
        {
            "MainMenuStatisticsViewOverviewSubViewShowAllSurgeries",
            "MainMenuStatisticsViewOverviewSubViewShowFailedSurgeries",
            "MainMenuStatisticsViewOverviewSubViewShowSucceededSurgeries"
        };

        public event Action<Surgery> OnDetailsRequested;

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            scrollView = rootElement.Q<ScrollView>("OverviewListView");
            surgerySelector = rootElement.Q<DropdownField>("SurgeryDropdownSelector");

            dateLabel = rootElement.Q<Label>("DateLabel");
            sortIcon = new Image();
            sortIcon.AddToClassList("clickable-entry");
            sortIcon.AddToClassList("sort-icon");
            sortIcon.name = "SortIcon";

            if (surgerySelector == null)
            {
                return;
            }

            dateLabel.Add(sortIcon);

            SetupLocalizedDropdownChoicesFromTable();

            dateLabel.RegisterCallback<ClickEvent>(_ => OnSortButtonClicked());
            sortDownSprite = Resources.Load<Sprite>("UI/Icons/sort_down");
            sortUpSprite = Resources.Load<Sprite>("UI/Icons/sort_up");
            UpdateSortIcon();


            LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;


            User user = DataManager.Instance?.CurrentUser;
            if (user != null && user.Surgeries != null && user.Surgeries.Count > 0)
            {
                allSurgeries = user.Surgeries;
                ApplyFilterAndSort();
            }
        }

        private void OnSelectedLocaleChanged(Locale locale)
        {
            SetupLocalizedDropdownChoicesFromTable();
        }

        private void UpdateSortIcon()
        {
            Sprite currentSprite = sortDescending ? sortDownSprite : sortUpSprite;

            if (currentSprite != null && currentSprite.texture != null)
            {
                sortIcon.sprite = currentSprite;
                sortIcon.style.width = 24;
                sortIcon.style.height = 24;

                sortIcon.MarkDirtyRepaint();
            }
        }


        private void OnSortButtonClicked()
        {
            sortDescending = !sortDescending;
            UpdateSortIcon();
            ApplyFilterAndSort();
        }

        public void RefreshSurgeries()
        {
            User user = DataManager.Instance?.CurrentUser;
            if (user != null && user.Surgeries != null && user.Surgeries.Count > 0)
            {
                allSurgeries = user.Surgeries;
                ApplyFilterAndSort();
            }
        }

        private void ApplyFilterAndSort()
        {
            if (allSurgeries == null)
                return;

            string selected = surgerySelector?.value ?? "";

            StringTable table = LocalizationSettings.StringDatabase.GetTable("UIToolkitStringTableCollection");

            string failedKey = table.GetEntry("MainMenuStatisticsViewOverviewSubViewShowFailedSurgeries")
                                    ?.GetLocalizedString() ?? "Failed";
            string succeededKey =
                table.GetEntry("MainMenuStatisticsViewOverviewSubViewShowSucceededSurgeries")?.GetLocalizedString() ??
                "Succeeded";

            List<Surgery> filtered = allSurgeries;

            if (selected == failedKey)
                filtered = allSurgeries.Where(s => !string.IsNullOrEmpty(s.GetFailureReasons())).ToList();

            else if (selected == succeededKey)
                filtered = allSurgeries.Where(s => string.IsNullOrEmpty(s.GetFailureReasons())).ToList();

            filtered = SortSurgeriesByTimestamp(filtered);

            FillSurgeries(filtered);
        }

        private List<Surgery> SortSurgeriesByTimestamp(List<Surgery> surgeries)
        {
            return sortDescending
                ? surgeries.OrderByDescending(s => s.Timestamp).ToList()
                : surgeries.OrderBy(s => s.Timestamp).ToList();
        }

        //Loads the localization table and applies dropdown choices.
        private void SetupLocalizedDropdownChoicesFromTable()
        {
            AsyncOperationHandle<StringTable> tableOp =
                LocalizationSettings.StringDatabase.GetTableAsync("UIToolkitStringTableCollection");

            if (tableOp.IsDone)
            {
                ApplyLocalizedChoices(tableOp.Result);
            }
            else
            {
                tableOp.Completed += op =>
                {
                    if (op.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                        ApplyLocalizedChoices(op.Result);
                    else
                        Debug.LogError("Error from loading the StringTable 'UIToolkitStringTableCollection'.");
                };
            }
        }

        //Fills the dropdown with localized text entries.
        private void ApplyLocalizedChoices(StringTable stringTable)
        {
            if (surgerySelector == null || stringTable == null)
                return;

            List<string> localizedChoices = new List<string>();

            foreach (string key in surgeryDropdownKeys)
            {
                StringTableEntry entry = stringTable.GetEntry(key);
                if (entry != null)
                {
                    localizedChoices.Add(entry.GetLocalizedString());
                }
                else
                {
                    Debug.LogWarning($"Localization key '{key}' not found.");
                    localizedChoices.Add($"[{key}]");
                }
            }

            surgerySelector.choices = localizedChoices;

            if (localizedChoices.Count > 0)
            {
                surgerySelector.value = localizedChoices[0];
                surgerySelector.index = 0;
            }
        }

        public void SubscribeToEvents()
        {
            surgerySelector.RegisterValueChangedCallback(SurgerySelectorChanged);
        }

        public void UnsubscribeFromEvents()
        {
            surgerySelector.UnregisterValueChangedCallback(SurgerySelectorChanged);
        }

        public void ResetViewSelections() => RefreshSurgeries();

        //Surgery dropdown filter logic
        private void SurgerySelectorChanged(ChangeEvent<string> evt)
        {
            ApplyFilterAndSort();
        }

        private void FillSurgeries(List<Surgery> surgeries)
        {
            // Clear existing entries in the ScrollView
            foreach (VisualElement child in scrollView.contentContainer.Children().ToList())
            {
                scrollView.contentContainer.Remove(child);
            }

            foreach (Surgery surgery in surgeries)
            {
                VisualElement entry = new();
                entry.AddToClassList("all-statistics-entry");

                // Make the whole entry clickable
                entry.RegisterCallback<ClickEvent>(_ => SwitchToDetailsView(surgery));
                entry.AddToClassList("clickable-entry"); // Style für hover etc. (optional)

                // Date column
                Label dateField = new(surgery.Timestamp.ToString("dd.MM.yyyy"));
                dateField.style.width = new StyleLength(150);
                dateField.name = "DateField";
                dateField.AddToClassList("table-entry");

                // Time column
                Label timeField = new(surgery.Timestamp.ToString("HH:mm:ss"));
                timeField.style.width = new StyleLength(75);
                timeField.name = "TimeField";
                timeField.AddToClassList("table-entry");

                // LLETZ column
                Label lletzField = new(surgery.LLETZ.ToString());
                lletzField.style.width = new StyleLength(75);
                lletzField.name = "LLETZField";
                lletzField.AddToClassList("table-entry");

                // Max Depth column
                Label maxDepthField = new(surgery.MaxDepthInMm.ToString("F1", CultureInfo.CurrentCulture));
                maxDepthField.style.width = new StyleLength(150);
                maxDepthField.name = "MaxDepthField";
                maxDepthField.AddToClassList("table-entry");

                // Success column
                Label successField = new((surgery.GetFailureReasons() != "") ? "x" : "✓");
                successField.style.width = new StyleLength(75);
                successField.name = "SuccessField";
                successField.style.color = successField.text == "x" ? ChartColors.Orange : ChartColors.Lime;
                successField.AddToClassList("table-entry");

                // Assemble the row
                entry.Add(dateField);
                entry.Add(timeField);
                entry.Add(lletzField);
                entry.Add(maxDepthField);
                entry.Add(successField);

                // Add to the scroll view
                scrollView.Add(entry);
            }
        }


        /// <summary>
        /// Invokes the OnDetailsRequested event with the provided surgery details.
        /// This method is typically called when the "Details" button is clicked,
        /// allowing MainMenuStatisticsView to handle the request
        /// for switching to the detailed view of the specified surgery.
        /// </summary>
        /// <param name="surgery">The surgery data to be passed to the event subscribers.</param>
        private void SwitchToDetailsView(Surgery surgery)
        {
            OnDetailsRequested?.Invoke(surgery);
        }
    }
}
