using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Helper;
using Object = UnityEngine.Object;

namespace VR_Koni.UI.Common.Scripts.Popup
{
    public class PopupScreenManager
    {
        private static PopupScreenManager instance;
        public static PopupScreenManager Instance => instance ??= new PopupScreenManager();
        
        private VisualElement rootElement;
        private Label headerLabel;
        private TextElement description;
        private Button leftButton;
        private Button rightButton;
        private Action currentActionLeft;
        private Action currentActionRight;

        private LocalizedString currentHeaderLocalized;
        private LocalizedString currentDescriptionLocalized;
        private LocalizedString currentLeftButtonLocalized;
        private LocalizedString currentRightButtonLocalized;

        private const int DEFAULT_HEADER_FONT_SIZE = 32;
        private const int DEFAULT_DESCRIPTION_FONT_SIZE = 20;

        //left button is probably always going to be a cancel button or smth negative so make it red
        internal static readonly Color defaultLeftButtonColor = new(0.7f, 0.35f, 0.1f);
        internal static readonly Color defaultRightButtonColor = new(0.2f, 0.6f, 0.8f);
        
        private PopupScreenManager() { }
        
        /// <summary>
        /// Standard method to display a popup
        /// </summary>
        /// <param name="headerLocalized"></param>
        /// <param name="descriptionLocalized"></param>
        /// <param name="leftButtonTextLocalized"></param>
        /// <param name="actionLeft"></param>
        /// <param name="rightButtonTextLocalized"></param>
        /// <param name="actionRight"></param>
        /// <param name="headerFontSize"></param>
        /// <param name="descriptionFontSize"></param>
        /// <param name="leftButtonColor"></param>
        /// <param name="rightButtonColor"></param>
        public void Show(
            LocalizedString headerLocalized,
            LocalizedString descriptionLocalized,
            LocalizedString leftButtonTextLocalized,
            Action actionLeft,
            LocalizedString rightButtonTextLocalized = null, //right button is optional 
            Action actionRight = null,
            int headerFontSize = DEFAULT_HEADER_FONT_SIZE,
            int descriptionFontSize = DEFAULT_DESCRIPTION_FONT_SIZE,
            Color? leftButtonColor = null,
            Color? rightButtonColor = null)
        {
            Initialize();
            
            currentHeaderLocalized = headerLocalized;
            currentDescriptionLocalized = descriptionLocalized;
            currentLeftButtonLocalized = leftButtonTextLocalized;
            currentRightButtonLocalized = rightButtonTextLocalized;

            rightButton.SetIsVisible(rightButtonTextLocalized != null);

            headerLabel.text = headerLocalized.GetLocalizedString();
            description.text = descriptionLocalized.GetLocalizedString();
            leftButton.text = leftButtonTextLocalized.GetLocalizedString();
            //since right button is optional
            if (rightButtonTextLocalized != null)
                rightButton.text = rightButtonTextLocalized.GetLocalizedString();

            headerLabel.style.fontSize = headerFontSize;
            description.style.fontSize = descriptionFontSize;

            leftButton.style.backgroundColor = leftButtonColor ?? defaultLeftButtonColor;
            rightButton.style.backgroundColor = rightButtonColor ?? defaultRightButtonColor;

            currentActionLeft = actionLeft;
            currentActionRight = actionRight;

            rightButton.SetIsVisible(rightButtonTextLocalized != null);
            rootElement.SetIsVisible(true);
        }
        /// <summary>
        /// Initializes the PopupScreenManager.
        /// Finds the UIDocument in the scene and adding the popup screen at the root level.
        /// Initializes the UI elements and sets up event listeners for button clicks.
        /// </summary>
        private void Initialize()
        {
            UIDocument uiDocument = Object.FindFirstObjectByType<UIDocument>();
            if (uiDocument == null)
            {
                Debug.LogError("PopupScreenManager initialization failed: UIDocument not found");
                return;
            }
            
            VisualElement rootVisualElement = uiDocument.rootVisualElement;
            if (rootVisualElement == null)
            {
                Debug.LogError("PopupScreenManager initialization failed: panelRoot is null");
                return;
            }
            
            VisualTreeAsset popupUxml = Resources.Load<VisualTreeAsset>("UI/Popup/PopupScreen");
            if (popupUxml == null)
            {
                Debug.LogError("PopupScreenManager initialization failed: popupUxml not found in Resources/UI/Popup");
                return;
            }
            
            rootElement = popupUxml.CloneTree();
            // needs to be added to the highest level VisualElement in the hierarchy
            while (rootVisualElement.parent is { } parentElement)
            {
                rootVisualElement = parentElement;
            }
            rootVisualElement.Add(rootElement);

            rootElement.SetIsVisible(false);

            headerLabel = rootElement.Q<Label>("Header");
            description = rootElement.Q<TextElement>("Description");
            leftButton = rootElement.Q<Button>("LeftButton");
            rightButton = rootElement.Q<Button>("RightButton");

            leftButton.clicked += OnLeftButtonClick;
            rightButton.clicked += OnRightButtonClick;

            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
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

        /// <summary>
        /// <see cref="OnLocaleChanged"/> updates the locale settings for the popup when its active
        /// </summary>
        /// <remarks>
        /// <param name="locale"> is not used but is required to match the signature
        /// of <see cref="LocalizationSettings.SelectedLocaleChanged"/>
        /// </param></remarks>
        /// <param name="locale"></param>
        private void OnLocaleChanged(Locale locale)
        {
            UpdatePopupText();
        }
        
        private void UpdatePopupText()
        {
            if (!rootElement.visible) return;

            if (currentHeaderLocalized != null)
                headerLabel.text = currentHeaderLocalized.GetLocalizedString();
            if (currentDescriptionLocalized != null)
                description.text = currentDescriptionLocalized.GetLocalizedString();
            if (currentLeftButtonLocalized != null)
                leftButton.text = currentLeftButtonLocalized.GetLocalizedString();
            if (currentRightButtonLocalized != null)
                rightButton.text = currentRightButtonLocalized.GetLocalizedString();
        }
    }
}
