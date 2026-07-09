using System.Collections.Generic;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Core.UI;
using VR_Koni.Domain;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Details.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Overview.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Trend.Scripts;
using VR_Koni.UI.Base;
using VR_Koni.UI.Components.Spinner;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Statistics.Scripts
{
    public class MainMenuStatisticsView : IMainMenuView, IStatisticsView
    {
        public LocalizedString ViewName => new LocalizedString
        {
            TableReference = ProjectConstants.StringTableStatistics,
            TableEntryReference = "Statistics.View.Title"
        };

        public VisualElement RootElement { get; private set; }

        private IMainMenuView[] allSubViews;
        private readonly MainMenuStatisticsSurgeryDetailsSubView surgeryDetailsSubView = new();
        private readonly MainMenuStatisticsOverviewSubView overviewSubView = new();
        private readonly MainMenuStatisticsTrendSubView trendSubView = new();

        private Label statisticsDetailTimestampLabel;
        private Label statisticsReviewSourceBadge;
        private Label statisticsUserBadge;
        private Label statisticsPatientBadge;

        private VisualElement statisticsContentRoot;
        private VisualElement statisticsEmptyState;
        private Spinner statisticsLoadingSpinner;
        private TabView statisticsTabView;
        private Tab overviewTab;
        private VisualElement detailsRoot;
        private IPatientRepository patientRepository;

        private ReviewDataSource currentSource;
        private bool             currentIsReadOnly;

        public StatisticsFilterState FilterState
        {
            get => overviewSubView.FilterState;
            set
            {
                overviewSubView.FilterState = value;
                trendSubView.FilterState = value;
            }
        }

        public void SelectOverview() => SwitchToOverviewSubView();
        public void ClearSelection() => ResetViewSelections();

        public void SetPatientRepository(IPatientRepository patientRepository)
        {
            this.patientRepository = patientRepository;
            overviewSubView.SetPatientRepository(patientRepository);
            if (detailsRoot != null)
            {
                surgeryDetailsSubView.SetupVisualElements(detailsRoot, patientRepository);
            }

        }

        public void SetPlatformService(IPlatformService platformService)
        {
            overviewSubView.SetPlatformService(platformService);
        }

        public void SetReviewServices(
            IReviewPatientSettingsRepository reviewPatientSettings,
            IReviewAssetPathResolver assetPathResolver)
        {
            overviewSubView.SetReviewPatientSettingsRepository(reviewPatientSettings);
            surgeryDetailsSubView.SetReviewServices(reviewPatientSettings, assetPathResolver);
        }

        public void SetReviewSourceInfo(ReviewDataSource source, bool isReadOnly)
        {
            currentSource     = source;
            currentIsReadOnly = isReadOnly;
            UpdateReviewSourceBadge();
        }

        private void UpdateReviewSourceBadge()
        {
            if (statisticsReviewSourceBadge == null || currentSource == null) return;

            UnityEngine.Localization.Tables.StringTable table = LocalizationSettings.StringDatabase.GetTable(ProjectConstants.StringTableStatistics);
            if (currentSource.SourceType == ReviewDataSourceType.Live)
            {
                statisticsReviewSourceBadge.text = table?.GetEntry("Statistics.Source.Live")?.GetLocalizedString() ?? string.Empty;
            }
            else
            {
                string format = table?.GetEntry("Statistics.Source.Downloaded")?.GetLocalizedString() ?? "Review source: {0}";
                statisticsReviewSourceBadge.text = string.Format(format, currentSource.Name);
            }

            statisticsReviewSourceBadge.SetIsVisible(true);
            statisticsReviewSourceBadge.EnableInClassList("review-source-badge--readonly", currentIsReadOnly);
        }

        public void SetReviewSourceVisible(bool visible)
        {
            statisticsReviewSourceBadge?.SetIsVisible(visible && currentSource != null);
        }

        public void SetSelectedUserInfo(string userInfo)
        {
            if (statisticsUserBadge != null)
            {
                statisticsUserBadge.text = userInfo;
                statisticsUserBadge.SetIsVisible(!string.IsNullOrEmpty(userInfo));
            }
        }

        public void SetSelectedUserVisible(bool visible)
        {
            statisticsUserBadge?.SetIsVisible(visible && !string.IsNullOrEmpty(statisticsUserBadge.text));
        }

        public void SetSelectedPatientInfo(string patientInfo)
        {
            if (statisticsPatientBadge != null)
            {
                statisticsPatientBadge.text = patientInfo;
                statisticsPatientBadge.SetIsVisible(!string.IsNullOrEmpty(patientInfo));
            }
        }

        public void SetSelectedPatientVisible(bool visible)
        {
            statisticsPatientBadge?.SetIsVisible(visible && !string.IsNullOrEmpty(statisticsPatientBadge.text));
        }

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            statisticsDetailTimestampLabel = rootElement.Q<Label>("StatisticsDetailTimestampLabel");
            statisticsReviewSourceBadge = rootElement.Q<Label>("StatisticsReviewSourceBadge");
            statisticsUserBadge = rootElement.Q<Label>("StatisticsUserBadge");
            statisticsPatientBadge = rootElement.Q<Label>("StatisticsPatientBadge");
            statisticsEmptyState = rootElement.Q<VisualElement>("StatisticsEmptyState");
            statisticsContentRoot = rootElement.Q<VisualElement>("StatisticsContentRoot");
            statisticsLoadingSpinner = rootElement.Q<Spinner>("StatisticsLoadingSpinner");
            statisticsTabView = rootElement.Q<TabView>();

            statisticsReviewSourceBadge?.SetIsVisible(false);
            statisticsUserBadge?.SetIsVisible(false);
            statisticsPatientBadge?.SetIsVisible(false);
            statisticsDetailTimestampLabel?.SetIsVisible(false);

            detailsRoot = statisticsContentRoot.Q<VisualElement>("MainMenuStatisticsSurgeryDetailsSubView");
            VisualElement overviewRoot = statisticsContentRoot.Q<VisualElement>("MainMenuStatisticsOverviewSubView");
            VisualElement trendRoot = statisticsContentRoot.Q<VisualElement>("MainMenuStatisticsTrendSubView");

            if (patientRepository != null)
                surgeryDetailsSubView.SetupVisualElements(detailsRoot, patientRepository);
            else
                surgeryDetailsSubView.SetupVisualElements(detailsRoot);
            overviewSubView.SetupVisualElements(overviewRoot);
            trendSubView.SetupVisualElements(trendRoot);

            allSubViews = new IMainMenuView[]
            {
                overviewSubView, trendSubView, surgeryDetailsSubView
            };


            overviewTab = statisticsTabView?
                          .Query<Tab>()
                          .Where(t => t.Q("MainMenuStatisticsOverviewSubView") != null)
                          .First();

            surgeryDetailsSubView.RootElement?.SetIsVisible(false);
            statisticsTabView?.SetIsVisible(false);
            statisticsContentRoot?.SetIsVisible(false);
            statisticsEmptyState?.SetIsVisible(true);
        }

        public void SetLoading(bool loading)
        {
            statisticsLoadingSpinner?.SetIsVisible(loading);

            // While loading, hide everything else; LoadData() restores the correct
            // visibility right after the data arrives, then SetLoading(false) hides the spinner.
            if (loading)
            {
                statisticsTabView?.SetIsVisible(false);
                statisticsContentRoot?.SetIsVisible(false);
                statisticsEmptyState?.SetIsVisible(false);
            }
        }

        public void LoadData(List<Surgery> surgeries, bool isSourceEmpty)
        {
            statisticsTabView?.SetIsVisible(!isSourceEmpty);
            statisticsContentRoot?.SetIsVisible(!isSourceEmpty);
            statisticsEmptyState?.SetIsVisible(isSourceEmpty);

            if (isSourceEmpty)
            {
                surgeryDetailsSubView.RootElement?.SetIsVisible(false);
                return;
            }

            overviewSubView.LoadSurgeries(surgeries);
            trendSubView.LoadSurgeries(surgeries);
            
            // Only switch to overview if no tab is currently active (initial load)
            if (statisticsTabView != null && statisticsTabView.activeTab == null)
            {
                ShowSubView(overviewSubView);
            }
        }

        public void SubscribeToEvents()
        {
            LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
            if (statisticsTabView != null)
            {
                statisticsTabView.activeTabChanged += OnActiveTabChanged;
            }

            overviewTab?.tabHeader.RegisterCallback<ClickEvent>(OnOverviewTabHeaderClicked);

            overviewSubView.OnDetailsRequested += SwitchToSurgeryDetailsWithSurgery;

            foreach (IMainMenuView view in allSubViews)
            {
                view.SubscribeToEvents();
            }
        }


        public void UnsubscribeFromEvents()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
            if (statisticsTabView != null)
            {
                statisticsTabView.activeTabChanged -= OnActiveTabChanged;
            }

            overviewSubView.OnDetailsRequested -= SwitchToSurgeryDetailsWithSurgery;
            overviewTab?.tabHeader.UnregisterCallback<ClickEvent>(OnOverviewTabHeaderClicked);

            foreach (IMainMenuView view in allSubViews)
            {
                view.UnsubscribeFromEvents();
            }
        }

        private void OnSelectedLocaleChanged(Locale _)
        {
            UpdateReviewSourceBadge();
        }

        public void ResetViewSelections()
        {
            foreach (IMainMenuView view in allSubViews)
            {
                view.ResetViewSelections();
            }
        }

        private void OnOverviewTabHeaderClicked(ClickEvent evt)
        {
            SwitchToOverviewSubView();
        }

        private void OnActiveTabChanged(Tab previousTab, Tab newTab)
        {
            if (newTab == null)
                return;
            if (newTab.Q("MainMenuStatisticsOverviewSubView") != null)
            {
                ShowSubView(overviewSubView);
            }
            else if (newTab.Q("MainMenuStatisticsTrendSubView") != null)
            {
                ShowSubView(trendSubView);
            }
        }

        private void ShowSubView(IMainMenuView selectedView)
        {
            foreach (IMainMenuView view in allSubViews)
            {
                view.RootElement.SetIsVisible(false);
                
                // Andere Views unsubscriben
                if (view != selectedView)
                {
                    view.UnsubscribeFromEvents();
                }
               
            }

            selectedView.ResetViewSelections();
            selectedView.RootElement.SetIsVisible(true);
            
            selectedView.SubscribeToEvents();

            if (statisticsDetailTimestampLabel != null)
            {
                statisticsDetailTimestampLabel.text = null;
                statisticsDetailTimestampLabel.RemoveFromClassList("selected");
                statisticsDetailTimestampLabel.SetIsVisible(false);
            }
        }
        
        

        private void SwitchToSurgeryDetailsWithSurgery(Surgery surgery)
        {
            foreach (IMainMenuView view in allSubViews)
            {
                view.RootElement.SetIsVisible(false);
            }
            
            overviewSubView.ClearListViewSelection();
            trendSubView.UnsubscribeFromEvents();
            
            surgeryDetailsSubView.ResetViewSelections();
            surgeryDetailsSubView.DisplaySelectedSurgery(surgery);
            surgeryDetailsSubView.RootElement.SetIsVisible(true);
            
            surgeryDetailsSubView.SubscribeToEvents();


            if (statisticsTabView != null && statisticsTabView.activeTab != null)
            {
                overviewTab.tabHeader.SetCheckedPseudoState(false);
                overviewTab.SetCheckedPseudoState(false);
            }

            if (statisticsDetailTimestampLabel != null)
            {
                statisticsDetailTimestampLabel.text = surgery.Timestamp.ToString("dd.MM.yyyy HH:mm");
                statisticsDetailTimestampLabel.AddToClassList("selected");
                statisticsDetailTimestampLabel.SetIsVisible(true);
            }
        }

        public void SwitchToOverviewSubView()
        {
            if (statisticsTabView != null && overviewTab != null)
            {
                statisticsTabView.activeTab = overviewTab;
                overviewTab.tabHeader.SetCheckedPseudoState(true);
                overviewTab.SetCheckedPseudoState(true);
            }
            ShowSubView(overviewSubView);
        }
    }
}
