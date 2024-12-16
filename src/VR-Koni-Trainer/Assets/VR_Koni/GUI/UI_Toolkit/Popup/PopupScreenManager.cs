using System;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.GUI.UI_Toolkit.Helper;

namespace VR_Koni.GUI.UI_Toolkit.Popup
{
    [RequireComponent(typeof(UIDocument))]
    public class PopupScreenManager : MonoBehaviour
    {
        private static PopupScreenManager instance;
        private VisualElement rootElement;
        private VisualElement popupContainer;
        private Label headerLabel, descriptionLabel;
        private Button leftButton, rightButton;
        private Action currentActionLeft, currentActionRight;

        private const int DEFAULT_HEADER_FONT_SIZE = 32;
        private const int DEFAULT_DESCRIPTION_FONT_SIZE = 20;
        //left button is probably always gonna be a cancel button or smth negative so make it red
        private static readonly Color defaultLeftButtonColor = new(1.0f, 0.3f, 0.0f);
        private static readonly Color defaultRightButtonColor = new(0, 0.75f, 1f);

        private void OnEnable()
        {
            if (instance && instance != this)
            {
                Debug.LogError($"Two instances of {nameof(PopupScreenManager)} were instantiated in the same scene! Errors should be expected");
                return;
            }

            instance = this;
            UIDocument uiDoc = GetComponent<UIDocument>();
            uiDoc.enabled = true;
            rootElement = uiDoc.rootVisualElement;
            rootElement.SetIsVisible(false);

            popupContainer = rootElement.Q<VisualElement>("Popup");
            headerLabel = rootElement.Q<Label>("Header");
            descriptionLabel = rootElement.Q<Label>("Description");
            leftButton = rootElement.Q<Button>("LeftButton");
            rightButton = rootElement.Q<Button>("RightButton");

            //handle text overflows if any
            TextOverflowHandler.AdjustTextToContainer(descriptionLabel, popupContainer);

            leftButton.clicked += OnLeftButtonClick;
            rightButton.clicked += OnRightButtonClick;
        }

        private void OnDisable()
        {
            leftButton.clicked -= OnLeftButtonClick;
            rightButton.clicked -= OnRightButtonClick;
            instance = null;
        }

        private void OnLeftButtonClick()
        {
            rootElement.SetIsVisible(false);
            currentActionLeft?.Invoke();
        }

        private void OnRightButtonClick()
        {
            rootElement.SetIsVisible(false);
            currentActionRight?.Invoke();
        }

        public static void Show(
            string header,
            string description,
            string leftButtonText,
            Action actionLeft,
            string rightButtonText = null,
            Action actionRight = null,
            int headerFontSize = DEFAULT_HEADER_FONT_SIZE,
            int descriptionFontSize = DEFAULT_DESCRIPTION_FONT_SIZE,
            Color? leftButtonColor = null,
            Color? rightButtonColor = null)
        {
            if (!instance)
            {
                Debug.LogError("PopupScreenManager.Show was called without it being initialised or enabled");
                return;
            }

            instance.rightButton.SetIsVisible(!string.IsNullOrEmpty(rightButtonText));

            instance.headerLabel.text = header;
            instance.descriptionLabel.text = description;

            instance.leftButton.text = leftButtonText;
            instance.rightButton.text = rightButtonText;

            instance.headerLabel.style.fontSize = headerFontSize;
            instance.descriptionLabel.style.fontSize = descriptionFontSize;

            instance.leftButton.style.backgroundColor = leftButtonColor ?? defaultLeftButtonColor;
            instance.rightButton.style.backgroundColor = rightButtonColor ?? defaultRightButtonColor;

            instance.currentActionLeft = actionLeft;
            instance.currentActionRight = actionRight;

            instance.rootElement.SetIsVisible(true);
        }

        public static void Show(string translationKey, string translationKeyLeftButton, Action actionLeft,
                                string translationKeyRightButton, Action actionRight = null)
        {
            //TODO: get text with translationKey + suffix (e.g. -header -description etc)
            throw new NotImplementedException();
        }
    }
}
