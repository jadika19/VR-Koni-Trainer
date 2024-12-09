using UnityEngine.UIElements;
using VR_Koni.UserData;
using VR_Koni.UserData.Export;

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

        /// <summary>
        /// defines what is to be done, when <see cref="exportStatisticsButton"/> is clicked on.
        /// </summary>
        private void ExportStatistics()
        {
            // Export initial data or perform preliminary actions
            DataManager.Instance.ExportAllStats();
            ExportExcel.ProcessAndExportDataAsync();
        }
    }
}
