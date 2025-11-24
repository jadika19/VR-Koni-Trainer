using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.GUI;
using VR_Koni.UI.Common.Scripts.Helper;
using VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Details.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Overview.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Trend.Scripts;
using VR_Koni.UserData;
using VR_Koni.Services;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Statistics.Scripts
{
    public class MainMenuStatisticsView : IMainMenuView
    {
        public LocalizedString ViewName => new LocalizedString
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuStatisticsViewName"
        };

        public VisualElement RootElement { get; private set; }

        private IMainMenuView[] allSubViews;
        private readonly MainMenuStatisticsSurgeryDetailsSubView surgeryDetailsSubView = new();
        private readonly MainMenuStatisticsOverviewSubView overviewSubView = new();
        private readonly MainMenuStatisticsTrendSubView trendSubView = new();

        private Label statisticsDetailTimestampLabel;

        private VisualElement statisticsContentRoot;
        private VisualElement statisticsEmptyState;
        private TabView statisticsTabView;

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            statisticsDetailTimestampLabel = rootElement.Q<Label>("StatisticsDetailTimestampLabel");
            statisticsEmptyState = rootElement.Q<VisualElement>("StatisticsEmptyState");
            statisticsContentRoot = rootElement.Q<VisualElement>("StatisticsContentRoot");
            statisticsTabView = rootElement.Q<TabView>(); // es gibt nur eins

            // SubView-Roots aus dem ContentRoot holen (nicht die im TabView!)
            var detailsRoot = statisticsContentRoot.Q<VisualElement>("MainMenuStatisticsSurgeryDetailsSubView");
            var overviewRoot = statisticsContentRoot.Q<VisualElement>("MainMenuStatisticsOverviewSubView");
            var trendRoot = statisticsContentRoot.Q<VisualElement>("MainMenuStatisticsTrendSubView");

            surgeryDetailsSubView.SetupVisualElements(detailsRoot);
            overviewSubView.SetupVisualElements(overviewRoot);
            trendSubView.SetupVisualElements(trendRoot);

            allSubViews = new IMainMenuView[]
            {
                overviewSubView,
                trendSubView,
                surgeryDetailsSubView
            };

            // Details zunächst ausblenden
            surgeryDetailsSubView.RootElement.SetIsVisible(false);

            ApplyStatisticsAvailability();

            // Standardmäßig Overview anzeigen, falls Statistik verfügbar
            if (DataManager.Instance?.CurrentUser != null &&
                StatisticsService.HasAnyOperationForCurrentUser())
            {
                ShowSubView(overviewSubView);
            }
        }

        private void ApplyStatisticsAvailability()
        {
            if (DataManager.Instance?.CurrentUser == null)
            {
                statisticsTabView?.SetIsVisible(false);
                statisticsContentRoot?.SetIsVisible(false);
                statisticsEmptyState?.SetIsVisible(true);
                return;
            }

            bool hasOps = StatisticsService.HasAnyOperationForCurrentUser();

            statisticsTabView?.SetIsVisible(hasOps);
            statisticsContentRoot?.SetIsVisible(hasOps);
            statisticsEmptyState?.SetIsVisible(!hasOps);

            if (!hasOps)
            {
                // keine OPs → Details sicherheitshalber aus
                surgeryDetailsSubView.RootElement?.SetIsVisible(false);
            }
        }

        public void SubscribeToEvents()
        {
            if (statisticsTabView != null)
            {
                statisticsTabView.activeTabChanged += OnActiveTabChanged;
            }
            overviewSubView.OnDetailsRequested += SwitchToSurgeryDetailsWithSurgery;

            foreach (IMainMenuView view in allSubViews)
            {
                view.SubscribeToEvents();
            }
        }

        public void UnsubscribeFromEvents()
        {
            if (statisticsTabView != null)
            {
                statisticsTabView.activeTabChanged -= OnActiveTabChanged;
            }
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

        /// <summary>
        /// Wird vom TabView aufgerufen, wenn der User einen Tab anklickt.
        /// </summary>
        private void OnActiveTabChanged(Tab previousTab, Tab newTab)
        {
            if (newTab == null)
                return;
            // Wir erkennen den Tab über die Instanz-Namen im Tab-Inhalt
            if (newTab.Q("MainMenuStatisticsOverviewSubView") != null)
            {
                ShowSubView(overviewSubView);
            }
            else if (newTab.Q("MainMenuStatisticsTrendSubView") != null)
            {
                ShowSubView(trendSubView);
            }
        }

        /// <summary>
        /// Blendet alle SubViews aus und nur den ausgewählten ein (Overview/Trend/Details).
        /// </summary>
        private void ShowSubView(IMainMenuView selectedView)
        {
            foreach (IMainMenuView view in allSubViews)
            {
                view.RootElement.SetIsVisible(false);
            }

            selectedView.ResetViewSelections();

            if (selectedView == trendSubView)
            {
                trendSubView.LoadTrendCharts(trendSubView.AllSurgeries);
            }

            selectedView.RootElement.SetIsVisible(true);

            if (statisticsDetailTimestampLabel != null)
            {
                statisticsDetailTimestampLabel.text = null;
                statisticsDetailTimestampLabel.RemoveFromClassList("selected");
            }
        }

        /// <summary>
        /// Wird aufgerufen, wenn in der Overview-SubView Details angefordert werden.
        /// </summary>
        private void SwitchToSurgeryDetailsWithSurgery(Surgery surgery)
        {
            foreach (IMainMenuView view in allSubViews)
            {
                view.RootElement.SetIsVisible(false);
            }

            surgeryDetailsSubView.ResetViewSelections();
            surgeryDetailsSubView.DisplaySelectedSurgery(surgery);
            surgeryDetailsSubView.RootElement.SetIsVisible(true);

            if (statisticsDetailTimestampLabel != null)
            {
                statisticsDetailTimestampLabel.text = surgery.Timestamp.ToString("dd.MM.yyyy HH:mm");
                statisticsDetailTimestampLabel.AddToClassList("selected");
            }
        }

        public void SwitchToOverviewSubView()
        {
            ShowSubView(overviewSubView);
        }
    }
}
