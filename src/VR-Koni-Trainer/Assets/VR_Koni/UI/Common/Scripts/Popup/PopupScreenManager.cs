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

        private PopupView popupView;

        private PopupScreenManager() { }

        public void Show(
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

            popupView.Show(
                header: headerLocalized,
                description: descriptionLocalized,
                leftText: leftButtonTextLocalized,
                onLeft: actionLeft,
                rightText: rightButtonTextLocalized,
                onRight: actionRight);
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

            if (popupView == null)
            {
                popupView = new PopupView();
            }

            if (popupView.panel == null)
            {
                if (popupView.parent != null)
                {
                    popupView.RemoveFromHierarchy();
                }

                VisualElement root = uiDocument.rootVisualElement;
                while (root.parent != null)
                {
                    root = root.parent;
                }

                root.Add(popupView);
            }
        }
    }
}
