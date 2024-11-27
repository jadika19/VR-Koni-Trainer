using UnityEngine.UIElements;
using VR_Koni.GUI.UI_Toolkit.Helper;
using VR_Koni.GUI.UI_Toolkit.MainMenu.Views.StatisticsViews;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views
{
    public class MainMenuStatisticsView : IMainMenuView
    {
        public string ViewName => "Statistiken";
        public VisualElement RootElement { get; private set; }

        private IMainMenuView[] allSubViews;
        private readonly MainMenuStatisticsLastTrySubView lastTrySubView = new();
        private readonly MainMenuStatisticsAllTriesSubView allTriesSubView = new();
        private readonly MainMenuStatisticsGraphsSubView graphsSubView = new();
        private Button lastTryViewButton, allTriesViewButton, graphsViewButton;
        private Button lastSelectedStatisticsViewButton;

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            allSubViews = new IMainMenuView[]
            {
                lastTrySubView, allTriesSubView, graphsSubView
            };

            lastTrySubView.SetupVisualElements(rootElement.Q("MainMenuStatisticsLastTrySubView"));
            allTriesSubView.SetupVisualElements(rootElement.Q("MainMenuStatisticsAllTriesSubView"));
            graphsSubView.SetupVisualElements(rootElement.Q("MainMenuStatisticsGraphsSubView"));

            lastTryViewButton = rootElement.Q<Button>("LastTryViewButton");
            allTriesViewButton = rootElement.Q<Button>("AllTriesViewButton");
            graphsViewButton = rootElement.Q<Button>("GraphsViewButton");

            SwitchToView(null, lastTrySubView);
        }

        public void SubscribeToEvents()
        {
            lastTryViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, lastTrySubView);
            allTriesViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, allTriesSubView);
            graphsViewButton.RegisterCallback<ClickEvent, IMainMenuView>(SwitchToView, graphsSubView);

            foreach (IMainMenuView view in allSubViews)
            {
                view.UnsubscribeFromEvents();
            }
        }

        public void UnsubscribeFromEvents()
        {
            lastTryViewButton.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            allTriesViewButton.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);
            graphsViewButton.UnregisterCallback<ClickEvent, IMainMenuView>(SwitchToView);

            foreach (IMainMenuView view in allSubViews)
            {
                view.UnsubscribeFromEvents();
            }
        }

        public void ResetViewSelections() => SwitchToView(null, lastTrySubView);

        private void SwitchToView(ClickEvent _, IMainMenuView selectedView)
        {
            foreach (IMainMenuView view in allSubViews)
            {
                view.RootElement.SetIsVisible(false);
            }

            selectedView.ResetViewSelections();
            selectedView.RootElement.SetIsVisible(true);
            
            AddClassToSelectedButton(
                                     selectedView == lastTrySubView ? lastTryViewButton :
                                     selectedView == allTriesSubView ? allTriesViewButton :
                                     selectedView == graphsSubView ? graphsViewButton :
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
    }
}
