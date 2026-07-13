using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.Core.Services;
using VR_Koni.Core.UI;
using VR_Koni.UI.Common.Scripts.Components.Charts;
using VR_Koni.UI.Common.Scripts.Components.InfoHover;
using VR_Koni.Domain;
using VR_Koni.Core.Repositories;
using VR_Koni.UI.Base;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Overview.Scripts
{
    [SuppressMessage("ReSharper", "RemoveRedundantBraces")]
    public class MainMenuStatisticsOverviewSubView : IMainMenuView
    {
        // ─── IMainMenuView ────────────────────────────────────────────────────────
        public LocalizedString ViewName => new LocalizedString
        {
            TableReference      = ProjectConstants.StringTableStatistics,
            TableEntryReference = "Overview.Filter.All"
        };

        public VisualElement RootElement { get; private set; }

        public StatisticsFilterState FilterState { get; set; }

        // ─── UI references ────────────────────────────────────────────────────────
        private MultiColumnListView listView;
        private DropdownField       userSelector;
        private DropdownField       patientSelector;
        private DropdownField       surgerySelector;

        // ─── State ────────────────────────────────────────────────────────────────
        private List<Surgery>      displayedList = new(); // bound to listView.itemsSource
        private IPatientRepository patientRepository;
        private IPlatformService   platformService;
        private bool isSyncing;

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
            {
                UpdatePatientDropdownChoices();
            }
        }

        public void SetReviewPatientSettingsRepository(IReviewPatientSettingsRepository repo)
        {
            if (RootElement != null)
            {
                RefreshView();
            }
        }

        public void SetPlatformService(IPlatformService service)
        {
            platformService = service;
        }

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            listView        = rootElement.Q<MultiColumnListView>("OverviewListView");
            userSelector    = rootElement.Q<DropdownField>("UserDropdownSelector");
            patientSelector = rootElement.Q<DropdownField>("PatientDropdownSelector");
            surgerySelector = rootElement.Q<DropdownField>("SurgeryDropdownSelector");

            if (listView == null || surgerySelector == null)
            {
                Debug.LogError("[StatisticsOverview] Required UI elements not found. Check UXML.");
                return;
            }

            SetupListViewCells();
            SetupColumnHeadersWithInfo();
            UpdateLocalizedDropdownChoices();
            UpdatePatientDropdownChoices();
            SetupLocalizedColumnTitles();

            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        public void LoadSurgeries(List<Surgery> surgeries)
        {
            displayedList.Clear();
            if (surgeries != null)
            {
                displayedList.AddRange(surgeries);
            }

            listView.ClearSelection();
            listView.selectedIndex = -1;
            
            RefreshView();
        }
        
        public void ClearListViewSelection()
        {
            listView.ClearSelection();
            listView.selectedIndex = -1;
        }

        public void SubscribeToEvents()
        {
            listView.ClearSelection();

            userSelector.RegisterValueChangedCallback(OnUserFilterChanged);
            surgerySelector.RegisterValueChangedCallback(OnSurgeryFilterChanged);
            patientSelector.RegisterValueChangedCallback(OnPatientFilterChanged);
            listView.columnSortingChanged += OnColumnSortingChanged;
            listView.RegisterCallback<ClickEvent>(OnListViewClicked);

            if (FilterState != null)
            {
                FilterState.OnChanged += UpdateUIFromState;
                UpdateUIFromState();
            }
        }

        public void UnsubscribeFromEvents()
        {
            listView.ClearSelection();

            userSelector.UnregisterValueChangedCallback(OnUserFilterChanged);
            surgerySelector.UnregisterValueChangedCallback(OnSurgeryFilterChanged);
            patientSelector.UnregisterValueChangedCallback(OnPatientFilterChanged);
            listView.columnSortingChanged -= OnColumnSortingChanged;
            listView.UnregisterCallback<ClickEvent>(OnListViewClicked);
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

            if (FilterState != null)
            {
                FilterState.OnChanged -= UpdateUIFromState;
            }
        }

        public void ResetViewSelections() => RefreshView();

        private void UpdateUIFromState()
        {
            if (FilterState == null || isSyncing) return;
            isSyncing = true;
            try
            {
                userSelector.SetIsVisible(FilterState.CanSelectUserScope);
                if (FilterState.CanSelectUserScope)
                {
                    UpdateUserDropdownChoices();
                }

                // Sync Surgery Selector
                StringTable table = LocalizationSettings.StringDatabase.GetTable(ProjectConstants.StringTableStatistics);
                string key = FilterState.Outcome switch
                {
                    OutcomeFilter.Failed => "Overview.Filter.Failed",
                    OutcomeFilter.Succeeded => "Overview.Filter.Succeeded",
                    _ => "Overview.Filter.All"
                };
                surgerySelector.value = table?.GetEntry(key)?.GetLocalizedString() ?? surgerySelector.value;

                // Sync Patient Selector
                UpdatePatientDropdownChoices();
                if (FilterState.Patient.Type == PatientFilterType.AllPatients)
                {
                    patientSelector.index = 0;
                }
                else
                {
                    IPatientData patient = patientRepository?.GetById(FilterState.Patient.PatientId);
                    if (patient != null)
                    {
                        patientSelector.value = patient.Name;
                    }
                }
            }
            finally
            {
                isSyncing = false;
            }
        }

        private void UpdateUserDropdownChoices()
        {
            StringTable table = LocalizationSettings.StringDatabase.GetTable(ProjectConstants.StringTableStatistics);
            string allUsersLabel = table?.GetEntry("Overview.Filter.AllUsers")?.GetLocalizedString() ?? "All users";

            List<string> choices = new List<string> { allUsersLabel };
            choices.AddRange(FilterState.UserOptions);
            userSelector.choices = choices;

            if (FilterState.UserScope.Type == UserScopeType.AllUsers)
            {
                userSelector.index = 0;
            }
            else if (FilterState.UserScope.Type == UserScopeType.SingleUser)
            {
                userSelector.value = FilterState.UserScope.Username;
            }
        }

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
                    IPatientData patient = patientRepository?.GetById(displayedList[i].PatientId);
                    ((Label)el).text = patient?.Name ?? "-";
                });

            SetupColumn("lletz",
                makeCell: () => MakeLabel("LLETZField", "table-entry"),
                bindCell: (el, i) => 
                {
                    bool failed = !string.IsNullOrEmpty(displayedList[i].GetFailureReasons());
                    ((Label)el).text = failed ? "-" : displayedList[i].LLETZ.ToString();
                });


            SetupColumn("depth",
                makeCell: () => MakeLabel("MaxDepthField", "table-entry"),
                bindCell: (el, i) =>
                    ((Label)el).text = displayedList[i].MaxDepthInMm.ToString("F1", CultureInfo.CurrentCulture));

            SetupColumn("referenceRange",
                makeCell: () => MakeLabel("ReferenceRangeField", "table-entry"),
                bindCell: (el, i) =>
                {
                    ((Label)el).text = FormatReferenceRange(displayedList[i]);
                });

            SetupColumn("success",
                makeCell: () => MakeLabel("SuccessField", "table-entry"),
                bindCell: (el, i) =>
                {
                    Label label = (Label)el;
                    bool failed = !string.IsNullOrEmpty(displayedList[i].GetFailureReasons());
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

        private string FormatReferenceRange(Surgery surgery)
        {
            if (surgery == null)
            {
                return "-";
            }

            if (surgery.ReferenceDepthMin != 0 && surgery.ReferenceDepthMax != 0)
            {
                return "(" + surgery.ReferenceDepthMin + " - " + surgery.ReferenceDepthMax + ")";
            }

            return "-";
        }

        // ─────────────────────────────────────────────────────────────────────────
        // Column headers with an info icon
        // ─────────────────────────────────────────────────────────────────────────

        private static Sprite sortUpIcon;
        private static Sprite sortDownIcon;
        private static Sprite SortUpIcon   => sortUpIcon   ??= Resources.Load<Sprite>("UI/Icons/sort_up");
        private static Sprite SortDownIcon => sortDownIcon ??= Resources.Load<Sprite>("UI/Icons/sort_down");

        private VisualElement dateSortIcon;

        private void SetupColumnHeadersWithInfo()
        {
            SetupColumnHeaderWithInfo("lletz",          "Overview.LLETZ.Label",          "Details.LLETZScore.Explanation");
            SetupColumnHeaderWithInfo("referenceRange", "Overview.ReferenceRange.Label", "Details.ReferenceRange.Explanation");
            SetupDateColumnHeader();
        }

        private void SetupDateColumnHeader()
        {
            Column col = listView.columns["date"];
            if (col == null)
            {
                Debug.LogWarning("[StatisticsOverview] Column 'date' not found.");
                return;
            }

            col.makeHeader = () =>
            {
                VisualElement headerContent = new() { name = "dateHeader" };
                headerContent.AddToClassList("column-header-with-info");

                Label label = new() { name = "dateHeaderLabel" };
                label.AddToClassList("column-header-label");
                label.SetBinding("text", new LocalizedString(ProjectConstants.StringTableStatistics, "Overview.Date.Label"));

                dateSortIcon = new VisualElement { name = "dateSortIcon" };
                dateSortIcon.AddToClassList("column-sort-icon");

                headerContent.Add(dateSortIcon);
                headerContent.Add(label);

                UpdateDateSortIcon();
                return headerContent;
            };
            col.bindHeader   = _ => { };
            col.unbindHeader = _ => { };
        }

        private void UpdateDateSortIcon()
        {
            if (dateSortIcon == null) return;

            SortColumnDescriptions sortDescs = listView.sortColumnDescriptions;
            bool isDatePrimary = sortDescs != null && sortDescs.Count > 0 && sortDescs[0].columnName == "date";
            bool ascending     = isDatePrimary && sortDescs[0].direction == SortDirection.Ascending;

            Sprite icon = ascending ? SortUpIcon : SortDownIcon;
            if (icon == null)
            {
                Debug.LogWarning("[StatisticsOverview] Sort icon sprite not found under Resources/UI/Icons.");
                return;
            }

            dateSortIcon.style.backgroundImage = new StyleBackground(icon);
        }

        // Builds a custom column header (localized title + InfoHover icon) via Unity's
        // Column.makeHeader API, the intended extension point for header content. The
        // icon is part of the header layout, so it needs none of the runtime injection,
        // overflow or offset workarounds the default auto-generated header required.
        // makeHeader/bindHeader/unbindHeader are assigned together: providing only
        // makeHeader triggers a NullReferenceException in
        // MultiColumnHeaderColumn.UnbindHeaderContent.
        private void SetupColumnHeaderWithInfo(string columnName, string titleEntry, string explanationEntry)
        {
            Column col = listView.columns[columnName];
            if (col == null)
            {
                Debug.LogWarning($"[StatisticsOverview] Column '{columnName}' not found.");
                return;
            }

            col.makeHeader = () =>
            {
                VisualElement headerContent = new() { name = $"{columnName}Header" };
                headerContent.AddToClassList("column-header-with-info");

                Label label = new() { name = $"{columnName}HeaderLabel" };
                label.AddToClassList("column-header-label");
                label.SetBinding("text", new LocalizedString(ProjectConstants.StringTableStatistics, titleEntry));

                InfoHover info = new() { name = $"{columnName}HeaderInfo" };
                info.AddToClassList("column-header-info");
                info.Table = ProjectConstants.StringTableStatistics;
                info.TableEntry = explanationEntry;
                info.HierarchyDepth = 10;
                info.SetPlatformService(platformService);

                headerContent.Add(info);
                headerContent.Add(label);
                return headerContent;
            };
            col.bindHeader   = _ => { };
            col.unbindHeader = _ => { };
        }

        // ─────────────────────────────────────────────────────────────────────────
        // Localized column titles
        // ─────────────────────────────────────────────────────────────────────────

        private void SetupLocalizedColumnTitles()
        {
            AsyncOperationHandle<StringTable> statsHandle =
                LocalizationSettings.StringDatabase.GetTableAsync(ProjectConstants.StringTableStatistics);

            if (statsHandle.IsDone)
                ApplyStatsTitles(statsHandle.Result);
            else
            {
                statsHandle.Completed += op =>
                {
                    if (op.Status == AsyncOperationStatus.Succeeded)
                        ApplyStatsTitles(op.Result);
                    else
                        Debug.LogError("[StatisticsOverview] Failed to load Statistics table for column titles.");
                };
            }
        }
        
        private void ApplyStatsTitles(StringTable table)
        {
            SetColumnTitle("time",           table, "Overview.Time.Label");
            SetColumnTitle("depth",          table, "Overview.MaxDepth.Label");
            SetColumnTitle("patient",        table, "Overview.Name.Label");
            SetColumnTitle("success",        table, "Overview.Success.Label");
            // "lletz" and "referenceRange" titles are owned by their custom makeHeader
            // headers (localized via a binding); see SetupColumnHeaderWithInfo.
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
        // Sorting
        // ─────────────────────────────────────────────────────────────────────────

        private void RefreshView()
        {
            IEnumerable<Surgery> sorted = ApplyColumnSort(displayedList);
            displayedList = sorted.ToList();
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
                    ? source.OrderBy(s =>    patientRepository?.GetById(s.PatientId)?.Name ?? "")
                    : source.OrderByDescending(s => patientRepository?.GetById(s.PatientId)?.Name ?? ""),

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

        private void OnUserFilterChanged(ChangeEvent<string> evt)
        {
            if (FilterState == null || isSyncing) return;
            if (userSelector.index == 0)
                FilterState.SetUserScope(UserScope.AllUsers());
            else if (userSelector.index > 0)
                FilterState.SetUserScope(UserScope.SingleUser(evt.newValue));
        }

        private void OnSurgeryFilterChanged(ChangeEvent<string> evt)
        {
            if (FilterState == null || isSyncing) return;
            StringTable table = LocalizationSettings.StringDatabase.GetTable(ProjectConstants.StringTableStatistics);
            
            if (evt.newValue == table?.GetEntry("Overview.Filter.Failed")?.GetLocalizedString())
                FilterState.SetOutcome(OutcomeFilter.Failed);
            else if (evt.newValue == table?.GetEntry("Overview.Filter.Succeeded")?.GetLocalizedString())
                FilterState.SetOutcome(OutcomeFilter.Succeeded);
            else
                FilterState.SetOutcome(OutcomeFilter.All);
        }

        private void OnPatientFilterChanged(ChangeEvent<string> evt)
        {
            if (FilterState == null || isSyncing) return;
            if (patientSelector.index == 0)
                FilterState.SetPatient(PatientFilter.AllPatients());
            else
            {
                IPatientData patient = patientRepository?.GetAll().FirstOrDefault(p => p.Name == evt.newValue);
                if (patient != null) FilterState.SetPatient(PatientFilter.SinglePatient(patient.ID));
            }
        }

        private void OnColumnSortingChanged()
        {
            RefreshView();
            UpdateDateSortIcon();
        }

        private void OnLocaleChanged(Locale _)
        {
            UpdateLocalizedDropdownChoices();
            UpdatePatientDropdownChoices();
            UpdateUserDropdownChoices();
            SetupLocalizedColumnTitles();
        }

        private void OnListViewClicked(ClickEvent evt)
        {
            Surgery surgery = listView.selectedItem as Surgery;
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

        private void UpdateLocalizedDropdownChoices()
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
            // Value is synced via UpdateUIFromState
        }

        private void UpdatePatientDropdownChoices()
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
            {
                choices.Add(p.Name);
            }

            patientSelector.choices = choices;
            // Value is synced via UpdateUIFromState
        }
    }
}
