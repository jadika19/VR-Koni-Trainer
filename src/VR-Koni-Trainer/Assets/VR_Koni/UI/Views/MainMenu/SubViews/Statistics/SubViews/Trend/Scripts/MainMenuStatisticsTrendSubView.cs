using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.Core.UI;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Common.SubViews.Depth.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Common.SubViews.Deviation.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Common.SubViews.Velocity.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Trend.SubViews.TrendOutcome.Scripts;
using VR_Koni.Domain;
using VR_Koni.UI.Base;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Trend.Scripts
{
    public class MainMenuStatisticsTrendSubView : IMainMenuView
    {
        private const int MaxDisplayedTrendSurgeries = 10;

        public LocalizedString ViewName => new LocalizedString();
        public VisualElement RootElement { get; private set; }
        
        public StatisticsFilterState FilterState { get; set; }

        private IUIView[] allSubViews;
        private DropdownField surgeryTrendSelector;
        private readonly LocalizedString lastOperationsLabel = new(ProjectConstants.StringTableStatistics, "Overview.Filter.LastOperations")
        {
            Arguments = new object[] { MaxDisplayedTrendSurgeries }
        };

        
        private readonly string[] surgeryDropdownKeys = {
            "Overview.Filter.LastOperations",
            "Overview.Filter.Failed",
            "Overview.Filter.Succeeded"
        };
        private readonly MainMenuStatisticsTrendOutcomeSubView outcomeSubView = new();
        private readonly MainMenuStatisticsDepthSubView depthSubView = new();
        private readonly MainMenuStatisticsVelocitySubView velocitySubView = new();
        private readonly MainMenuStatisticsDeviationSubView deviationSubView = new();
        
        private Button lastSelectedStatisticsSubViewButton;
        private Button trendOutcomeButton;
        private Button trendDepthButton;
        private Button trendVelocityButton;
        private Button trendDeviationButton;
        private List<Surgery> allSurgeries = new List<Surgery>();
        private bool isSyncing;

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            allSubViews = new IUIView[]
            {
                outcomeSubView, depthSubView, velocitySubView, deviationSubView
            };
            
            outcomeSubView.SetupVisualElements(rootElement.Q("MainMenuStatisticsTrendOutcomeSubView"));
            depthSubView.SetupVisualElements(rootElement.Q("MainMenuStatisticsDepthSubView"));
            velocitySubView.SetupVisualElements(rootElement.Q("MainMenuStatisticsVelocitySubView"));
            deviationSubView.SetupVisualElements(rootElement.Q("MainMenuStatisticsDeviationSubView"));
            
            trendOutcomeButton = rootElement.Q<Button>("TrendOutcomeButton");
            trendDepthButton = rootElement.Q<Button>("TrendDepthButton");
            trendVelocityButton = rootElement.Q<Button>("TrendVelocityButton");
            trendDeviationButton = rootElement.Q<Button>("TrendDeviationButton");
            surgeryTrendSelector = rootElement.Q<DropdownField>("SurgeryTrendDropdownSelector");
            
            SwitchToView(null, outcomeSubView);
            
            SetupLocalizedDropdownChoicesFromTable();
            LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
        }

        public void LoadSurgeries(List<Surgery> surgeries)
        {
            allSurgeries = surgeries ?? new List<Surgery>();
            outcomeSubView.LoadSurgeries(allSurgeries);
            ApplyCurrentFilterAndLoadCharts();
        }

        private void OnSelectedLocaleChanged(Locale locale)
        {
            SetupLocalizedDropdownChoicesFromTable();
        }

        //Loads the localization table and applies dropdown choices.
        private void SetupLocalizedDropdownChoicesFromTable()
        {
            var tableOp = LocalizationSettings.StringDatabase.GetTableAsync(ProjectConstants.StringTableStatistics);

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
                        Debug.LogError("Error loading the StringTable 'Statistics'.");
                };
            }
        }

        //Fills the dropdown with localized text entries.
        private void ApplyLocalizedChoices(StringTable stringTable)
        {
            if (surgeryTrendSelector == null || stringTable == null)
                return;

            List<string> localizedChoices = new List<string>();

            foreach (string key in surgeryDropdownKeys)
            {
                if (key == "Overview.Filter.LastOperations")
                {
                    localizedChoices.Add(lastOperationsLabel.GetLocalizedString());
                    continue;
                }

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

            surgeryTrendSelector.choices = localizedChoices;

            if (localizedChoices.Count > 0)
            {
                surgeryTrendSelector.value = localizedChoices[0];
                surgeryTrendSelector.index = 0;
            }
        }

        public void SubscribeToEvents()
        {
            trendOutcomeButton.RegisterCallback<ClickEvent, IUIView>(SwitchToView, outcomeSubView);
            trendDepthButton.RegisterCallback<ClickEvent, IUIView>(SwitchToView, depthSubView);
            trendVelocityButton.RegisterCallback<ClickEvent, IUIView>(SwitchToView, velocitySubView);
            trendDeviationButton.RegisterCallback<ClickEvent, IUIView>(SwitchToView, deviationSubView);
            surgeryTrendSelector.RegisterValueChangedCallback(SurgeryTrendSelectorChanged);
            
            foreach (IUIView view in allSubViews)
            {
                view.SubscribeToEvents();
            }

            if (FilterState != null)
            {
                FilterState.OnChanged += UpdateUIFromState;
                UpdateUIFromState();
            }
        }

        public void UnsubscribeFromEvents()
        {
            trendOutcomeButton.UnregisterCallback<ClickEvent, IUIView>(SwitchToView);
            trendDepthButton.UnregisterCallback<ClickEvent, IUIView>(SwitchToView);
            trendVelocityButton.UnregisterCallback<ClickEvent, IUIView>(SwitchToView);
            trendDeviationButton.UnregisterCallback<ClickEvent, IUIView>(SwitchToView);
            surgeryTrendSelector.UnregisterValueChangedCallback(SurgeryTrendSelectorChanged);
            LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
            
            foreach (IUIView view in allSubViews)
            {
                view.UnsubscribeFromEvents();
            }

            if (FilterState != null)
            {
                FilterState.OnChanged -= UpdateUIFromState;
            }
        }

        private void UpdateUIFromState()
        {
            if (FilterState == null || isSyncing) return;
            isSyncing = true;
            try
            {
                // Sync Surgery Selector
                StringTable table = LocalizationSettings.StringDatabase.GetTable(ProjectConstants.StringTableStatistics);
                string value = FilterState.Outcome switch
                {
                    OutcomeFilter.Failed => table?.GetEntry("Overview.Filter.Failed")?.GetLocalizedString(),
                    OutcomeFilter.Succeeded => table?.GetEntry("Overview.Filter.Succeeded")?.GetLocalizedString(),
                    _ => lastOperationsLabel.GetLocalizedString()
                };
                if (!string.IsNullOrEmpty(value))
                {
                    surgeryTrendSelector.value = value;
                }
            }
            finally
            {
                isSyncing = false;
            }
        }
        
        //Surgery dropdown filter logic        
        private void SurgeryTrendSelectorChanged(ChangeEvent<string> evt)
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


        public void ResetViewSelections()
        {
            foreach (IUIView view in allSubViews)
            {
                view.ResetViewSelections();
            }

            ApplyCurrentFilterAndLoadCharts();
        }
        
        private void SwitchToView(ClickEvent _, IUIView selectedView)
        {
            foreach (IUIView view in allSubViews)
            {
                view.RootElement.SetIsVisible(false);
            }

            selectedView.RootElement.SetIsVisible(true);
            
            AddClassToSelectedButton(
                                     selectedView == outcomeSubView ? trendOutcomeButton :
                                     selectedView == depthSubView ? trendDepthButton :
                                     selectedView == velocitySubView ?  trendVelocityButton:
                                     selectedView == deviationSubView ?  trendDeviationButton:
                                     null
                                    );

            if (selectedView == outcomeSubView)
            {
                surgeryTrendSelector.SetIsVisible(false);
                
            }
            else
            {
                surgeryTrendSelector.SetIsVisible(true);
            }
        }
        
        private void AddClassToSelectedButton(Button selectedButton)
        {
            lastSelectedStatisticsSubViewButton?.RemoveFromClassList("selected");
            selectedButton?.AddToClassList("selected");
            lastSelectedStatisticsSubViewButton = selectedButton;
        }

        public void LoadTrendCharts(List<Surgery> surgeries)
        {
            Surgery[] latestSurgeries = surgeries
                                        .OrderByDescending(s => s.Timestamp)
                                        .Take(MaxDisplayedTrendSurgeries)
                                        .ToArray();

            depthSubView.DisplaySelectedSurgeries(latestSurgeries);
            deviationSubView.DisplaySelectedSurgeries(latestSurgeries);
            velocitySubView.DisplaySelectedSurgeries(latestSurgeries);
        }

        private void ApplyCurrentFilterAndLoadCharts()
        {
            LoadTrendCharts(allSurgeries);
        }

    }
}
