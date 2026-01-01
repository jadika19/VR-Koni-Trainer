using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace VR_Koni.UI.Common.Scripts.Popup
{
    public class PopupScreenManager
    {
        private static PopupScreenManager instance;
        public static PopupScreenManager Instance => instance ??= new PopupScreenManager();

        public PopupView popupView;
        private UIDocument currentUIDocument;

        private PopupScreenManager() { }
        
        public void ShowStandardPopup(
            LocalizedString headerLocalized,
            LocalizedString descriptionLocalized,
            LocalizedString leftButtonTextLocalized,
            Action actionLeft,
            LocalizedString rightButtonTextLocalized = null,
            Action actionRight = null)
        {
            Initialize();
            
            if (popupView == null)
            {
                Debug.LogError("PopupScreenManager: PopupView not initialized. Ensure a UIDocument exists in the scene.");
                return;
            }

            popupView.ShowStandardPopup(
                                        header: headerLocalized,
                                        description: descriptionLocalized,
                                        leftText: leftButtonTextLocalized,
                                        onLeft: actionLeft,
                                        rightText: rightButtonTextLocalized,
                                        onRight: actionRight);
        }
        public void ShowVrPopup(
            LocalizedString headerLocalized,
            LocalizedString descriptionLocalized,
            LocalizedString leftButtonTextLocalized,
            LocalizedString infoTipTextLocalized,
            LocalizedString checkboxLabelLocalized,
            Action actionLeft,
            bool checkboxDefaultValue,
            bool checkboxInteractable,
            LocalizedString rightButtonTextLocalized = null,
            Action actionRight = null)
        {
            Initialize();
            
            if (popupView == null)
            {
                Debug.LogError("PopupScreenManager: PopupView not initialized. Ensure a UIDocument exists in the scene.");
                return;
            }

            popupView.ShowVrPopup(
                header: headerLocalized,
                description: descriptionLocalized,
                leftText: leftButtonTextLocalized,
                infoText: infoTipTextLocalized,
                checkbox: checkboxLabelLocalized,
                checkboxInteractable: checkboxInteractable,
                checkboxDefaultValue: checkboxDefaultValue,
                onLeft: actionLeft,
                rightText: rightButtonTextLocalized,
                onRight: actionRight);
        }

        public void ShowWithProgress(
            LocalizedString headerLocalized,
            LocalizedString descriptionLocalized,
            LocalizedString leftButtonTextLocalized = null,
            Action actionLeft = null)
        {
            Initialize();
            
            if (popupView == null)
            {
                Debug.LogError("PopupScreenManager: PopupView not initialized. Ensure a UIDocument exists in the scene.");
                return;
            }

            /*
            popupView.Show(
                header: headerLocalized,
                description: descriptionLocalized,
                leftText: leftButtonTextLocalized,
                onLeft: actionLeft ?? (() => {}),
                rightText: null,
                onRight: null,
                showProgressBar: true);
            */
        }

        public void UpdateProgress(float value, string title = null)
        {
            if (popupView != null)
            {
                //popupView.UpdateProgress(value, title);
            }
        }

        public void Hide()
        {
            popupView?.Hide();
        }

        private void Initialize()
        {
            UIDocument uiDocument = UnityEngine.Object.FindFirstObjectByType<UIDocument>();
            if (uiDocument == null)
            {
                Debug.LogError("PopupScreenManager: No UIDocument found in scene");
                return;
            }

            // Check if we need to reinitialize due to UIDocument change
            bool needsReinit = currentUIDocument != uiDocument;
            currentUIDocument = uiDocument;

            if (popupView == null)
            {
                popupView = new PopupView();
                needsReinit = true;
            }

            // Reinitialize if UIDocument changed or popup is not in hierarchy
            if (needsReinit || popupView.panel == null)
            {
                if (popupView.parent != null)
                {
                    popupView.RemoveFromHierarchy();
                }

                // Add directly to the UIDocument's root, not searching for parent
                VisualElement root = uiDocument.rootVisualElement;
                root.Add(popupView);
            }
        }
    }
}
