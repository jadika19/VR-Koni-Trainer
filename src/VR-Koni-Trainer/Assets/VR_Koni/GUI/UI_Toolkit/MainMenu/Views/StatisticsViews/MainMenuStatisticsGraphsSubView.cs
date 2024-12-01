using UnityEngine.UIElements;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views.StatisticsViews
{
    public class MainMenuStatisticsGraphsSubView : IMainMenuView
    {
        public string ViewName => string.Empty;
        private VisualElement scrollViewElement;
        public VisualElement RootElement { get; private set; }
        
        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            scrollViewElement = rootElement.Query<ScrollView>("graphScrollView");
            //TODO: add graph
         }

        public void SubscribeToEvents() {}
        public void UnsubscribeFromEvents() {}
        public void ResetViewSelections() {}
    }
}
