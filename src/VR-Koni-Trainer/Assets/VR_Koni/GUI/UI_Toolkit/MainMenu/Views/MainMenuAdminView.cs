using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.UserData;
using VR_Koni.UserData.Export;
using VR_Koni.GUI.UI_Toolkit.Popup;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views
{
    public class MainMenuAdminView : IMainMenuView
    {
        public LocalizedString ViewName => new LocalizedString { TableReference =  ProjectConstants.LocalizationTableName, TableEntryReference = "MainMenuAdminViewName" };
        public VisualElement RootElement { get; private set; }
        
        private Button exportStatisticsButton;
        private Toggle adminConfirmToggle;

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            exportStatisticsButton = rootElement.Q<Button>("ExportStatisticsButton");
            adminConfirmToggle = rootElement.Q<Toggle>("AdminConfirmToggle");
        }

        public void SubscribeToEvents()
        {
            exportStatisticsButton.clicked += ShowConfirmationPopup;
        }

        public void UnsubscribeFromEvents()
        {
            exportStatisticsButton.clicked -= ShowConfirmationPopup;
        }

        public void ResetViewSelections() 
        {
        }
        
        private void ShowConfirmationPopup()
        {
            PopupScreenManager.Show(
                                    header: "Statistiken exportieren",
                                    description: "Ich bin damit einverstanden, dass die exportierten Daten nur für" +
                                                 " akademische Zwecke und nicht für die Benotung verwendet werden sollen.",
                                    leftButtonText: "Abbrechen",
                                    actionLeft: () => { },
                                    rightButtonText: "Zustimmen",
                                    actionRight: OnConfirmExport,
                                    headerFontSize:40,
                                    descriptionFontSize:22
                                   );
        }

        private void OnConfirmExport()
        {
            DataManager.Instance.ExportAllStats();
            ExportExcel.ProcessAndExportDataAsync();
        }
    }
}
