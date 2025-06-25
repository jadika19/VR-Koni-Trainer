using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.UserData;
using VR_Koni.UserData.Export;
using VR_Koni.GUI.UI_Toolkit.Popup;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views
{
    public class MainMenuAdminView : IMainMenuView
    {
        public LocalizedString ViewName => new LocalizedString
        {
            TableReference = "UIToolkitStringTableCollection",
            TableEntryReference = "MainMenuAdminViewName"
        };

        public VisualElement RootElement { get; private set; }
        
        private Button exportStatisticsButton;
        private Toggle adminConfirmToggle;
        private LocalizedString popupHeaderLocalized;
        private LocalizedString popupDescriptionLocalized;
        private LocalizedString popupLeftButtonText;
        private LocalizedString popupRightButtonText;
        private LocalizedString popupSuccsessHeaderLocalized;
        private LocalizedString popupSuccsessBodyLocalized;
        private LocalizedString popupSuccsessButtonLocalized;

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            exportStatisticsButton = rootElement.Q<Button>("ExportStatisticsButton");
            adminConfirmToggle = rootElement.Q<Toggle>("AdminConfirmToggle");

            popupHeaderLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupHeader"
            };
            popupDescriptionLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupWarning"
            };
            popupLeftButtonText = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupLeftButtonText"
            };
            popupRightButtonText = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupRightButtonText"
            };

            popupSuccsessHeaderLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupSuccsessHeader"
            };
            popupSuccsessBodyLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupSuccsessBody"
            };
            popupSuccsessButtonLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupSuccsessButton"
            };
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
            PopupScreenManager.Instance.Show(
                headerLocalized: popupHeaderLocalized,
                descriptionLocalized: popupDescriptionLocalized,
                leftButtonTextLocalized: popupLeftButtonText,
                actionLeft: () => {},
                rightButtonTextLocalized: popupRightButtonText,
                actionRight: OnConfirmExport,
                headerFontSize:40,
                descriptionFontSize:22
            );
        }

        private void OnConfirmExport()
        {
            ExportExcel.InitializeExcelExport();

            PopupScreenManager.Instance.Show(
                headerLocalized: popupSuccsessHeaderLocalized,
                descriptionLocalized: popupSuccsessBodyLocalized,
                leftButtonTextLocalized: popupSuccsessButtonLocalized,
                actionLeft: () => { },
                headerFontSize: 40,
                descriptionFontSize: 22,
                leftButtonColor: PopupScreenManager.defaultRightButtonColor
            );
        }
    }
}
