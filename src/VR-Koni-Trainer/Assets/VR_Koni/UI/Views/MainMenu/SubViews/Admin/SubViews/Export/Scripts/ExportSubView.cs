using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Helper;
using VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts;
using VR_Koni.UI.Common.Scripts.Popup;
using VR_Koni.UserData.Export;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.Export.Scripts
{
    public class ExportSubView : IMainMenuView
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
        private LocalizedString popupCancelHeaderLocalized;
        private LocalizedString popupCancelBodyLocalized;
        private LocalizedString popupSuccsessButtonLocalized;
        private PopupView popupView;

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
            popupCancelHeaderLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupCancelHeader"
            };
            popupCancelBodyLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupCancelBody"
            };
            popupSuccsessButtonLocalized = new LocalizedString
            {
                TableReference = "UIToolkitStringTableCollection",
                TableEntryReference = "MainMenuAdminViewExportPopupSuccsessButton"
            };

            popupView = new PopupView();
            RootElement.Add(popupView);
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
            if (popupView == null)
            {
                // Fallback: execute export directly if popup is not available
                OnConfirmExport();
                return;
            }

            popupView.Show(
                header: popupHeaderLocalized,
                description: popupDescriptionLocalized,
                leftText: popupLeftButtonText,
                onLeft: () => { },
                rightText: popupRightButtonText,
                onRight: OnConfirmExport);
        }

        private async void OnConfirmExport()
        {
            ExportExcel exportExcel = new ExportExcel();
            bool exportSuccessful = await exportExcel.InitializeExcelExport();

            if (popupView == null) return;

            if (!exportSuccessful)
            {
                popupView.Show(
                    header: popupCancelHeaderLocalized,
                    description: popupCancelBodyLocalized,
                    leftText: popupSuccsessButtonLocalized,
                    onLeft: () => { });
                return;
            }

            popupView.Show(
                header: popupSuccsessHeaderLocalized,
                description: popupSuccsessBodyLocalized,
                leftText: popupSuccsessButtonLocalized,
                onLeft: () => { });
        }
    }
}
