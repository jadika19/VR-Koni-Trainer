using UnityEngine.UIElements;
using VR_Koni.UserData;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views
{
    public class MainMenuAdminView : IMainMenuView
    {
        public string ViewName => "Administrator";
        public VisualElement RootElement { get; private set; }
        private Button exportStatisticsButton;

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            exportStatisticsButton = rootElement.Q<Button>("ExportStatisticsButton");
        }

        public void SubscribeToEvents()
        {
            exportStatisticsButton.clicked += ExportStatistics;
        }

        public void UnsubscribeFromEvents()
        {
            exportStatisticsButton.clicked -= ExportStatistics;
        }

        public void ResetViewSelections() {}

        private void ExportStatistics()
        {
            // TODO : give User feedback (eg. Data exported to the desktop) (design team)
            DataManager.Instance.ExportAllStats();
        }
    }
}
