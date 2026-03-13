using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;
using VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Common.SubViews.Depth.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Common.SubViews.Deviation.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Common.SubViews.Velocity.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Trend.SubViews.TrendOutcome.Scripts;
using VR_Koni.Domain;
using VR_Koni.UI.Base;
using VR_Koni.UserData;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Trend.Scripts
{
    public class MainMenuStatisticsTrendSubView : IMainMenuView
    {
        public LocalizedString ViewName => new LocalizedString();
        public VisualElement RootElement { get; private set; }
        
        private IUIView[] allSubViews;
        private DropdownField surgeryTrendSelector;
        public List<Surgery> AllSurgeries => allSurgeries;

        
        private readonly string[] surgeryDropdownKeys = {
            "MainMenuStatisticsViewOverviewSubViewShowAllSurgeries",
            "MainMenuStatisticsViewOverviewSubViewShowFailedSurgeries",
            "MainMenuStatisticsViewOverviewSubViewShowSucceededSurgeries"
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

            
            User user = DataManager.Instance?.CurrentUser;
            if (user != null && user.Surgeries != null && user.Surgeries.Count > 0)
            {
                allSurgeries = user.Surgeries;
                LoadTrendCharts(allSurgeries);
            }
        }

        private void OnSelectedLocaleChanged(Locale locale)
        {
            SetupLocalizedDropdownChoicesFromTable();
        }

        //Loads the localization table and applies dropdown choices.
        private void SetupLocalizedDropdownChoicesFromTable()
        {
            var tableOp = LocalizationSettings.StringDatabase.GetTableAsync("UIToolkitStringTableCollection");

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
            if (surgeryTrendSelector == null || stringTable == null)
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
        }

        public void UnsubscribeFromEvents()
        {
            trendOutcomeButton.UnregisterCallback<ClickEvent, IUIView>(SwitchToView);
            trendDepthButton.UnregisterCallback<ClickEvent, IUIView>(SwitchToView);
            trendVelocityButton.UnregisterCallback<ClickEvent, IUIView>(SwitchToView);
            trendDeviationButton.UnregisterCallback<ClickEvent, IUIView>(SwitchToView);
            surgeryTrendSelector.UnregisterValueChangedCallback(SurgeryTrendSelectorChanged);
            
            foreach (IUIView view in allSubViews)
            {
                view.UnsubscribeFromEvents();
            }
        }
        
        //Surgery dropdown filter logic        
        private void SurgeryTrendSelectorChanged(ChangeEvent<string> evt)
        {
            if (allSurgeries == null || allSurgeries.Count == 0)
                return;
    
            string selected = evt.newValue;
    
            StringTable table = LocalizationSettings.StringDatabase.GetTable("UIToolkitStringTableCollection");
    
            string failedKey = table.GetEntry("MainMenuStatisticsViewOverviewSubViewShowFailedSurgeries")?.GetLocalizedString() ?? "Failed";
            string succeededKey = table.GetEntry("MainMenuStatisticsViewOverviewSubViewShowSucceededSurgeries")?.GetLocalizedString() ?? "Succeeded";

            List<Surgery> filtered = allSurgeries;

            if (selected == failedKey)
            {
                filtered = allSurgeries.Where(s => !string.IsNullOrEmpty(s.GetFailureReasons())).ToList();
            }
            else if (selected == succeededKey)
            {
                filtered = allSurgeries.Where(s => string.IsNullOrEmpty(s.GetFailureReasons())).ToList();
            }

            LoadTrendCharts(filtered);
        }


        public void ResetViewSelections()
        {
            foreach (IUIView view in allSubViews)
            {
                view.ResetViewSelections();
            }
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

        public void Reload()
        {
            allSurgeries = DataManager.Instance?.CurrentUser?.Surgeries ?? new List<Surgery>();
            LoadTrendCharts(allSurgeries);
        }

        public void LoadTrendCharts(List<Surgery> surgeries)
        {
            depthSubView.DisplaySelectedSurgeries(surgeries.Take(5).ToArray());
            deviationSubView.DisplaySelectedSurgeries(surgeries.Take(5).ToArray());
            velocitySubView.DisplaySelectedSurgeries(surgeries.Take(5).ToArray());
        }

    }
}
