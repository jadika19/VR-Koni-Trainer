using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.GUI;
using VR_Koni.UI.Common.Scripts.Helper;
using VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Details.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Overview.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Trend.Scripts;
using VR_Koni.UserData;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Statistics.Scripts
{
    public class MainMenuStatisticsView : IMainMenuView
    {
        public LocalizedString ViewName => new LocalizedString { TableReference =  ProjectConstants.UiToolKitLocalizationTableName, TableEntryReference = "MainMenuStatisticsViewName" };
        public VisualElement RootElement { get; private set; }

        private IMainMenuView[] allSubViews;
        private readonly MainMenuStatisticsSurgeryDetailsSubView surgeryDetailsSubView = new();
        private readonly MainMenuStatisticsOverviewSubView overviewSubView = new();
        private readonly MainMenuStatisticsTrendSubView trendSubView = new();

        private Label statisticsDetailTimestampLabel;
        
        private ToggleButtonGroup statisticsToggleButtonGroup;
        private Button lastSelectedStatisticsViewButton;
        private Button overviewButton;
        private Button trendButton;

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            allSubViews = new IMainMenuView[]
            {
                overviewSubView, trendSubView, surgeryDetailsSubView
            };

            surgeryDetailsSubView.SetupVisualElements(rootElement.Q("MainMenuStatisticsSurgeryDetailsSubView"));
            overviewSubView.SetupVisualElements(rootElement.Q("MainMenuStatisticsOverviewSubView"));
            trendSubView.SetupVisualElements(rootElement.Q("MainMenuStatisticsTrendSubView"));
            
            statisticsDetailTimestampLabel = rootElement.Q<Label>("StatisticsDetailTimestampLabel");
            
            statisticsToggleButtonGroup = rootElement.Q<ToggleButtonGroup>("StatisticsToggleButtonGroup");
            statisticsToggleButtonGroup.allowEmptySelection = true;
            
            overviewButton = rootElement.Q<Button>("OverviewButton");
            trendButton = rootElement.Q<Button>("TrendButton");
            
            SwitchToView(null, overviewSubView);
        }

        public void SubscribeToEvents()
        {
            overviewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, overviewSubView);
            trendButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, trendSubView);

            overviewSubView.OnDetailsRequested += SwitchToSurgeryDetailsWithSurgery;
            foreach (IMainMenuView view in allSubViews)
            {
                view.SubscribeToEvents();
            }
        }

        public void UnsubscribeFromEvents()
        {
            overviewButton.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            trendButton.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);

            overviewSubView.OnDetailsRequested -= SwitchToSurgeryDetailsWithSurgery;
            foreach (IMainMenuView view in allSubViews)
            {
                view.UnsubscribeFromEvents();
            }
        }

        public void ResetViewSelections()
        {
            foreach (IMainMenuView view in allSubViews)
            {
                view.ResetViewSelections();
            }
        }

        private void SwitchToView(ClickEvent _, IMainMenuView selectedView)
        {
            foreach (IMainMenuView view in allSubViews)
            {
                view.RootElement.SetIsVisible(false);
            }
             selectedView.ResetViewSelections();
            if (selectedView == trendSubView)
            {
                trendSubView.LoadTrendCharts();
            }
            selectedView.RootElement.SetIsVisible(true);
            
            statisticsDetailTimestampLabel.text = null;
            statisticsDetailTimestampLabel.RemoveFromClassList("selected");
            
            AddClassToSelectedButton(
                                     selectedView == overviewSubView ? overviewButton :
                                     selectedView == trendSubView ? trendButton :
                                     null
                                     );

           
        }
        
        /// <summary>
        /// Adds the "selected" class to the provided button and removes it from the previously selected button.
        /// </summary>
        /// <param name="selectedButton">The button to which the "selected" class will be added.</param>
        private void AddClassToSelectedButton(Button selectedButton)
        {
            lastSelectedStatisticsViewButton?.RemoveFromClassList("selected");
            selectedButton?.AddToClassList("selected");
            lastSelectedStatisticsViewButton = selectedButton;
        }

       
        private void SwitchToSurgeryDetailsWithSurgery(Surgery surgery)
        {
           
            foreach (IMainMenuView view in allSubViews)
            {
                view.RootElement.SetIsVisible(false);
            }
            
            surgeryDetailsSubView.ResetViewSelections();
            surgeryDetailsSubView.DisplaySelectedSurgery(surgery);
            surgeryDetailsSubView.RootElement.SetIsVisible(true);
            statisticsDetailTimestampLabel.text = surgery.Timestamp.ToString("dd.MM.yyyy HH:mm");
            statisticsDetailTimestampLabel.AddToClassList("selected");
            
            lastSelectedStatisticsViewButton?.RemoveFromClassList("selected");
            
            overviewButton?.RemoveFromClassList("selected");
       
         
        }
        public void SwitchToOverviewSubView()
        {
            SwitchToView(null, overviewSubView);
        }
    }
}
