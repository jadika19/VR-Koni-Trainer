using System.Linq;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Helper;
using VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Common.SubViews.Depth.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Common.SubViews.Deviation.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Common.SubViews.Velocity.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Trend.SubViews.TrendOutcome.Scripts;
using VR_Koni.UserData;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Trend.Scripts
{
    public class MainMenuStatisticsTrendSubView : IMainMenuView
    {
        public LocalizedString ViewName => new LocalizedString();
        public VisualElement RootElement { get; private set; }
        
        private IUIView[] allSubViews;
        
        private readonly MainMenuStatisticsTrendOutcomeSubView outcomeSubView = new();
        private readonly MainMenuStatisticsDepthSubView depthSubView = new();
        private readonly MainMenuStatisticsVelocitySubView velocitySubView = new();
        private readonly MainMenuStatisticsDeviationSubView deviationSubView = new();
        
        private Button lastSelectedStatisticsSubViewButton;
        private Button trendOutcomeButton;
        private Button trendDepthButton;
        private Button trendVelocityButton;
        private Button trendDeviationButton;
        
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
            
            SwitchToView(null, outcomeSubView);
        }

        public void SubscribeToEvents()
        {
            trendOutcomeButton.RegisterCallback<ClickEvent, IUIView>(SwitchToView, outcomeSubView);
            trendDepthButton.RegisterCallback<ClickEvent, IUIView>(SwitchToView, depthSubView);
            trendVelocityButton.RegisterCallback<ClickEvent, IUIView>(SwitchToView, velocitySubView);
            trendDeviationButton.RegisterCallback<ClickEvent, IUIView>(SwitchToView, deviationSubView);
            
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
            
            foreach (IUIView view in allSubViews)
            {
                view.UnsubscribeFromEvents();
            }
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
        }
        
        private void AddClassToSelectedButton(Button selectedButton)
        {
            lastSelectedStatisticsSubViewButton?.RemoveFromClassList("selected");
            selectedButton?.AddToClassList("selected");
            lastSelectedStatisticsSubViewButton = selectedButton;
        }

        public void LoadTrendCharts()
        {
            User user = DataManager.Instance?.CurrentUser;
            if (user != null && user.Surgeries != null && user.Surgeries.Count > 0)
            {
                depthSubView.DisplaySelectedSurgeries(user.Surgeries.Take(5).ToArray());
                deviationSubView.DisplaySelectedSurgeries(user.Surgeries.Take(5).ToArray());
                velocitySubView.DisplaySelectedSurgeries(user.Surgeries.Take(5).ToArray());
            }
        }
    }
}
