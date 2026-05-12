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
using VR_Koni.Core;
using VR_Koni.Core.UI;
using VR_Koni.UI.Common.Scripts.Components.Charts;
using VR_Koni.Domain;
using VR_Koni.Core.Repositories;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Overview.Scripts
{
    public class MainMenuStatisticsOverviewSubView : IMainMenuView
    {
        // ─── IMainMenuView ────────────────────────────────────────────────────────
        public LocalizedString ViewName => new LocalizedString
        {
            TableReference      = ProjectConstants.StringTableStatistics,
            TableEntryReference = "Overview.Filter.All"
        };

        public VisualElement RootElement { get; private set; }

        // ─── UI references ────────────────────────────────────────────────────────
        private MultiColumnListView listView;
        private DropdownField       patientSelector;
        private DropdownField       surgerySelector;

        // ─── State ────────────────────────────────────────────────────────────────
        private List<Surgery>      allSurgeries  = new();
        private List<Surgery>      displayedList = new(); // bound to listView.itemsSource
        private IPatientRepository patientRepository;

        // ─── Localization ─────────────────────────────────────────────────────────
        private readonly string[] surgeryDropdownKeys =
        {
            "Overview.Filter.All",
            "Overview.Filter.Failed",
            "Overview.Filter.Succeeded"
        };

        // ─── Events ───────────────────────────────────────────────────────────────
        public event Action<Surgery> OnDetailsRequested;
        
        public void SetPatientRepository(IPatientRepository repo)
        {
            patientRepository = repo;
            if (RootElement != null)
                SetupPatientDropdownChoices();
        }

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            listView        = rootElement.Q<MultiColumnListView>("OverviewListView");
            patientSelector = rootElement.Q<DropdownField>("PatientDropdownSelector");
            surgerySelector = rootElement.Q<DropdownField>("SurgeryDropdownSelector");

            if (listView == null || surgerySelector == null)
            {
                Debug.LogError("[StatisticsOverview] Required UI elements not found. Check UXML.");
                return;
            }

            SetupListViewCells();
            SetupLocalizedDropdownChoices();
            SetupPatientDropdownChoices();
            SetupLocalizedColumnTitles();

            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        public void LoadSurgeries(List<Surgery> surgeries)
        {
            allSurgeries = surgeries ?? new List<Surgery>();
            listView.ClearSelection();
            listView.selectedIndex = -1;

            ApplyFilterAndSort();
        }
        
        public void ClearListViewSelection()
        {
            listView.ClearSelection();
            listView.selectedIndex = -1;
            displayedList.Clear();
            listView.itemsSource = displayedList;
            listView.Rebuild();
        }

        public void SubscribeToEvents()
        {
            // Erst clearen, dann subscriben – verhindert Event-Replay beim Zurückkehren
            listView.ClearSelection();
            
            surgerySelector.RegisterValueChangedCallback(OnSurgeryFilterChanged);
            patientSelector.RegisterValueChangedCallback(OnPatientFilterChanged);
            listView.columnSortingChanged += OnColumnSortingChanged;
            listView.selectionChanged     += OnSelectionChanged;
        }

        public void UnsubscribeFromEvents()
        {
            // Selection clearen, bevor Events abgemeldet werden – verhindert Event-Replay
            listView.ClearSelection();
            
            surgerySelector.UnregisterValueChangedCallback(OnSurgeryFilterChanged);
            patientSelector.UnregisterValueChangedCallback(OnPatientFilterChanged);
            listView.columnSortingChanged -= OnColumnSortingChanged;
            listView.selectionChanged     -= OnSelectionChanged;
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        public void ResetViewSelections() => ApplyFilterAndSort();

        // ─────────────────────────────────────────────────────────────────────────
        // MultiColumnListView cell setup
        // ─────────────────────────────────────────────────────────────────────────

        private void SetupListViewCells()
        {
            listView.itemsSource = displayedList;

            SetupColumn("date",
                makeCell: () => MakeLabel("DateField", "table-entry"),
                bindCell: (el, i) => ((Label)el).text = displayedList[i].Timestamp.ToString("dd.MM.yyyy"));

            SetupColumn("time",
                makeCell: () => MakeLabel("TimeField", "table-entry"),
                bindCell: (el, i) => ((Label)el).text = displayedList[i].Timestamp.ToString("HH:mm:ss"));

            SetupColumn("patient",
                makeCell: () => MakeLabel("PatientField", "table-entry"),
                bindCell: (el, i) =>
                {
                    IPatientData patient = patientRepository?.GetById(displayedList[i].FindingID);
                    ((Label)el).text = patient?.Name ?? "-";
                });

            SetupColumn("lletz",
                makeCell: () => MakeLabel("LLETZField", "table-entry"),
                bindCell: (el, i) => ((Label)el).text = displayedList[i].LLETZ.ToString());

            SetupColumn("depth",
                makeCell: () => MakeLabel("MaxDepthField", "table-entry"),
                bindCell: (el, i) =>
                    ((Label)el).text = displayedList[i].MaxDepthInMm.ToString("F1", CultureInfo.CurrentCulture));

            SetupColumn("referenceRange",
                makeCell: () => MakeLabel("ReferenceRangeField", "table-entry"),
                bindCell: (el, i) =>
                {
                    IPatientData patient = patientRepository?.GetById(displayedList[i].FindingID);
                    ((Label)el).text = "(" + patient?.IdealCuttingDepth.x.ToString() + " - " + patient?.IdealCuttingDepth.y.ToString() + ")" ;
                });

            SetupColumn("success",
                makeCell: () => MakeLabel("SuccessField", "table-entry"),
                bindCell: (el, i) =>
                {
                    Label label = (Label)el;
                    bool  failed = !string.IsNullOrEmpty(displayedList[i].GetFailureReasons());
                    label.text        = failed ? "x" : "✓";
                    label.style.color = failed ? ChartColors.Orange : ChartColors.Lime;
                });
        }

        /// <summary>Wires makeCell + bindCell for one named column.</summary>
        private void SetupColumn(string columnName,
                                  Func<VisualElement>         makeCell,
                                  Action<VisualElement, int>  bindCell)
        {
            Column col = listView.columns[columnName];
            if (col == null)
            {
                Debug.LogWarning($"[StatisticsOverview] Column '{columnName}' not found.");
                return;
            }
            col.makeCell = makeCell;
            col.bindCell = bindCell;
        }

        private static Label MakeLabel(string name, string ussClass)
        {
            Label label = new();
            label.name  = name;
            label.AddToClassList(ussClass);
            return label;
        }

        // ─────────────────────────────────────────────────────────────────────────
        // Localized column titles
        // (replaces the old TableHeaderContainer Labels with their Bindings)
        // ─────────────────────────────────────────────────────────────────────────

        private void SetupLocalizedColumnTitles()
        {
            AsyncOperationHandle<StringTable> statsHandle =
                LocalizationSettings.StringDatabase.GetTableAsync(ProjectConstants.StringTableStatistics);

            if (statsHandle.IsDone)
                ApplyStatsTitles(statsHandle.Result);
            else
                statsHandle.Completed += op =>
                {
                    if (op.Status == AsyncOperationStatus.Succeeded)
                        ApplyStatsTitles(op.Result);
                    else
                        Debug.LogError("[StatisticsOverview] Failed to load Statistics table for column titles.");
                };
        }
        
        private void ApplyStatsTitles(StringTable table)
        {
            SetColumnTitle("date",           table, "Overview.Date.Label");
            SetColumnTitle("time",           table, "Overview.Time.Label");
            SetColumnTitle("depth",          table, "Overview.MaxDepth.Label");
            SetColumnTitle("referenceRange", table, "Overview.ReferenceRange.Label");
            SetColumnTitle("patient",        table, "Overview.Name.Label");
            SetColumnTitle("success",        table, "Overview.Success.Label");
        }

        
        private void SetColumnTitle(string columnName, StringTable table, string entryKey)
        {
            string title = table?.GetEntry(entryKey)?.GetLocalizedString();
            if (title != null && listView?.columns[columnName] != null)
                listView.columns[columnName].title = title;
            else
                Debug.LogWarning($"[StatisticsOverview] Column title not resolved: column='{columnName}' entry='{entryKey}'");
        }

        // ─────────────────────────────────────────────────────────────────────────
        // Filtering & sorting
        // ─────────────────────────────────────────────────────────────────────────

        private void ApplyFilterAndSort()
        {
            if (allSurgeries == null) return;

            // ── Patient filter ──────────────────────────────────────────────────
            string selectedPatient = patientSelector?.value ?? "All";
            int patientID = selectedPatient == "All" ? -1
                : patientRepository?.GetAll()
                      .FirstOrDefault(p => p.Name == selectedPatient)?.ID ?? -1;

            IEnumerable<Surgery> filtered = patientID == -1
                ? allSurgeries
                : allSurgeries.Where(s => s.FindingID == patientID);

            // ── Surgery-type filter (localized) ─────────────────────────────────
            StringTable table = LocalizationSettings.StringDatabase
                                    .GetTable(ProjectConstants.StringTableStatistics);

            string failedLabel    = table?.GetEntry("Overview.Filter.Failed")   ?.GetLocalizedString() ?? "Failed";
            string succeededLabel = table?.GetEntry("Overview.Filter.Succeeded")?.GetLocalizedString() ?? "Succeeded";

            string selected = surgerySelector?.value ?? "";
            if (selected == failedLabel)
                filtered = filtered.Where(s => !string.IsNullOrEmpty(s.GetFailureReasons()));
            else if (selected == succeededLabel)
                filtered = filtered.Where(s =>  string.IsNullOrEmpty(s.GetFailureReasons()));

            // ── Column sort ──────────────────────────────────────────────────────
            filtered = ApplyColumnSort(filtered);

            // ── Push to ListView ─────────────────────────────────────────────────
            displayedList.Clear();
            displayedList.AddRange(filtered);
            listView.itemsSource = displayedList;
            listView.Rebuild();
        }

        private IEnumerable<Surgery> ApplyColumnSort(IEnumerable<Surgery> source)
        {
            SortColumnDescriptions sortDescs = listView.sortColumnDescriptions;

            if (sortDescs == null || sortDescs.Count == 0)
                return source.OrderByDescending(s => s.Timestamp); // default: newest first

            SortColumnDescription primary   = sortDescs[0];
            bool                  ascending = primary.direction == SortDirection.Ascending;

            return primary.columnName switch
            {
                "date"    => ascending
                    ? source.OrderBy(s => s.Timestamp)
                    : source.OrderByDescending(s => s.Timestamp),

                "patient" => ascending
                    ? source.OrderBy(s =>    patientRepository?.GetById(s.FindingID)?.Name ?? "")
                    : source.OrderByDescending(s => patientRepository?.GetById(s.FindingID)?.Name ?? ""),

                "lletz"   => ascending
                    ? source.OrderBy(s => s.LLETZ)
                    : source.OrderByDescending(s => s.LLETZ),

                "depth"   => ascending
                    ? source.OrderBy(s => s.MaxDepthInMm)
                    : source.OrderByDescending(s => s.MaxDepthInMm),

                "success" => ascending
                    ? source.OrderBy(s => s.GetFailureReasons())
                    : source.OrderByDescending(s => s.GetFailureReasons()),

                _         => source.OrderByDescending(s => s.Timestamp)
            };
        }

        // ─────────────────────────────────────────────────────────────────────────
        // Event handlers
        // ─────────────────────────────────────────────────────────────────────────

        private void OnSurgeryFilterChanged(ChangeEvent<string> _) => ApplyFilterAndSort();
        private void OnPatientFilterChanged(ChangeEvent<string> _) => ApplyFilterAndSort();
        private void OnColumnSortingChanged()                       => ApplyFilterAndSort();

        private void OnLocaleChanged(Locale _)
        {
            SetupLocalizedDropdownChoices();
            SetupPatientDropdownChoices();
            SetupLocalizedColumnTitles();
        }

        private void OnSelectionChanged(IEnumerable<object> selected)
        {
            Surgery surgery = selected.OfType<Surgery>().FirstOrDefault();
            if (surgery == null) return;

            // Fire first, then clear – so the subscriber receives the event
            // before the selection state is reset.
            OnDetailsRequested?.Invoke(surgery);

            // Defer ClearSelection by one frame so the ListView does not
            // immediately re-trigger a selection-changed with an empty list.
            listView.schedule.Execute(() => listView.ClearSelection());
        }

        // ─────────────────────────────────────────────────────────────────────────
        // Dropdown setup
        // ─────────────────────────────────────────────────────────────────────────

        private void SetupLocalizedDropdownChoices()
        {
            AsyncOperationHandle<StringTable> handle =
                LocalizationSettings.StringDatabase.GetTableAsync(ProjectConstants.StringTableStatistics);

            if (handle.IsDone)
            {
                ApplyLocalizedChoices(handle.Result);
            }
            else
            {
                handle.Completed += op =>
                {
                    if (op.Status == AsyncOperationStatus.Succeeded)
                        ApplyLocalizedChoices(op.Result);
                    else
                        Debug.LogError("[StatisticsOverview] Failed to load StringTable 'Statistics'.");
                };
            }
        }

        private void ApplyLocalizedChoices(StringTable table)
        {
            if (surgerySelector == null || table == null) return;

            List<string> choices = new();
            foreach (string key in surgeryDropdownKeys)
            {
                StringTableEntry entry = table.GetEntry(key);
                choices.Add(entry != null ? entry.GetLocalizedString() : $"[{key}]");
            }

            surgerySelector.choices = choices;
            if (choices.Count > 0)
            {
                surgerySelector.value = choices[0];
                surgerySelector.index = 0;
            }
        }

        private void SetupPatientDropdownChoices()
        {
            if (patientRepository == null || patientSelector == null) return;

            AsyncOperationHandle<StringTable> handle =
                LocalizationSettings.StringDatabase.GetTableAsync(ProjectConstants.StringTableStatistics);

            if (handle.IsDone)
            {
                ApplyPatientChoices(handle.Result);
            }
            else
            {
                handle.Completed += op =>
                {
                    if (op.Status == AsyncOperationStatus.Succeeded)
                        ApplyPatientChoices(op.Result);
                    else
                        Debug.LogError("[StatisticsOverview] Failed to load StringTable 'Statistics' for patient choices.");
                };
            }
        }

        private void ApplyPatientChoices(StringTable table)
        {
            if (patientSelector == null) return;

            string allPatientsLabel = table?.GetEntry("Overview.Filter.AllPatients")?.GetLocalizedString() ?? "All";

            List<string> choices = new() { allPatientsLabel };
            foreach (IPatientData p in patientRepository.GetAll())
                choices.Add(p.Name);

            patientSelector.choices = choices;
            if (choices.Count > 0)
            {
                patientSelector.value = choices[0];
                patientSelector.index = 0;
            }
        }
    }
}
