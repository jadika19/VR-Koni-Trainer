using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using Unity.Properties;

namespace VR_Koni.UI.Common.Scripts.Popup
{
    [UxmlElement]
    public partial class PopupView : VisualElement
    {
        public static readonly string ussClassName = "popup-view";
        public static readonly string overlayUssClassName = "popup-view__overlay";
        public static readonly string containerUssClassName = "popup-view__container";
        public static readonly string checkboxContainerUssClassName = "popup-view__checkbox-container";
        public static readonly string headerUssClassName = "popup-view__header";
        public static readonly string descriptionUssClassName = "popup-view__description";
        public static readonly string infoTipUssClassName = "popup-view__info-tip";
        public static readonly string checkboxLabelUssClassName = "popup-view__checkbox-label";
        public static readonly string checkboxToggleUssClassName = "popup-view__checkbox-toggle";
        public static readonly string buttonsUssClassName = "popup-view__buttons";
        public static readonly string leftButtonUssClassName = "popup-view__left-button";
        public static readonly string rightButtonUssClassName = "popup-view__right-button";

        private VisualElement overlay;
        private VisualElement container;
        private VisualElement checkboxContainer;
        private Label headerLabel;
        private TextElement descriptionText;
        private VisualElement buttonsContainer;
        private Label checkboxLabel;
        private Toggle checkboxToggle;
        private TextElement infoTipText;

        public Button leftButton { get; private set; }
        public Button rightButton { get; private set; }

        private Action actionLeft;
        private Action actionRight;

        private LocalizedString headerLocalized;
        private LocalizedString descriptionLocalized;
        private LocalizedString leftButtonLocalized;
        private LocalizedString rightButtonLocalized;
        private LocalizedString infoTipLocalized;
        private LocalizedString checkboxLabelLocalized;
        
        [UxmlAttribute]
        [CreateProperty]
        public bool CheckboxValue
        {
            get => checkboxToggle != null && checkboxToggle.value;
            set
            {
                if (checkboxToggle != null)
                    checkboxToggle.value = value;
            }
        }

        [UxmlAttribute]
        [CreateProperty]
        public string InfoTipText
        {
            get => infoTipText?.text ?? string.Empty;
            set
            {
                if (infoTipText != null)
                    infoTipText.text = value ?? string.Empty;
            }
        }

        [UxmlAttribute]
        [CreateProperty]
        public string CheckboxLabel
        {
            get => checkboxLabel?.text ?? string.Empty;
            set
            {
                if (checkboxLabel != null)
                    checkboxLabel.text = value ?? string.Empty;
            }
        }


        [UxmlAttribute]
        [CreateProperty]
        public string HeaderText
        {
            get => headerLabel?.text ?? string.Empty;
            set
            {
                if (headerLabel != null)
                    headerLabel.text = value ?? string.Empty;
            }
        }

        [UxmlAttribute]
        [CreateProperty]
        public string DescriptionText
        {
            get => descriptionText?.text ?? string.Empty;
            set
            {
                if (descriptionText != null)
                    descriptionText.text = value ?? string.Empty;
            }
        }

        [UxmlAttribute]
        [CreateProperty]
        public string LeftButtonText
        {
            get => leftButton?.text ?? string.Empty;
            set
            {
                if (leftButton != null)
                    leftButton.text = value ?? string.Empty;
            }
        }

        [UxmlAttribute]
        [CreateProperty]
        public string RightButtonText
        {
            get => rightButton?.text ?? string.Empty;
            set
            {
                if (rightButton != null)
                {
                    rightButton.text = value ?? string.Empty;
                    rightButton.style.display = string.IsNullOrEmpty(value) ? DisplayStyle.None : DisplayStyle.Flex;
                }
            }
        }

        public PopupView()
        {
            AddToClassList(ussClassName);
            BuildVisualHierarchy();
            RegisterCallbacks();

            style.position = Position.Absolute;
            style.top = 0;
            style.left = 0;
            style.right = 0;
            style.bottom = 0;
            style.display = DisplayStyle.None;
        }

        private void BuildVisualHierarchy()
        {
            overlay = new VisualElement();
            overlay.AddToClassList(overlayUssClassName);
            Add(overlay);

            container = new VisualElement();
            container.AddToClassList(containerUssClassName);
            overlay.Add(container);

            headerLabel = new Label();
            headerLabel.AddToClassList(headerUssClassName);
            container.Add(headerLabel);

            descriptionText = new TextElement();
            descriptionText.AddToClassList(descriptionUssClassName);
            container.Add(descriptionText);

            // Checkbox-Container
            checkboxContainer = new VisualElement();
            checkboxContainer.style.flexDirection = FlexDirection.Row;
            checkboxContainer.AddToClassList(checkboxContainerUssClassName);
            container.Add(checkboxContainer);

            checkboxLabel = new Label();
            checkboxLabel.AddToClassList(checkboxLabelUssClassName);
            checkboxContainer.Add(checkboxLabel);

            checkboxToggle = new Toggle();
            checkboxToggle.AddToClassList(checkboxToggleUssClassName);
            checkboxContainer.Add(checkboxToggle);



            infoTipText = new TextElement();
            infoTipText.AddToClassList(infoTipUssClassName);
            container.Add(infoTipText);


            buttonsContainer = new VisualElement();
            buttonsContainer.AddToClassList(buttonsUssClassName);
            container.Add(buttonsContainer);

            leftButton = new Button();
            leftButton.AddToClassList("button");
            leftButton.AddToClassList("button-orange");
            leftButton.AddToClassList("button-big");
            leftButton.AddToClassList(leftButtonUssClassName);
            buttonsContainer.Add(leftButton);

            rightButton = new Button();
            rightButton.AddToClassList("button");
            rightButton.AddToClassList("button-blue");
            rightButton.AddToClassList("button-big");
            rightButton.AddToClassList(rightButtonUssClassName);
            buttonsContainer.Add(rightButton);
        }

        private void RegisterCallbacks()
        {
            if (leftButton != null) leftButton.clicked += OnLeftClicked;
            if (rightButton != null) rightButton.clicked += OnRightClicked;
            LocalizationSettings.SelectedLocaleChanged += _ => UpdateLocalizedTexts();
        }

        public void ShowVrPopup(
            LocalizedString header,
            LocalizedString description,
            LocalizedString leftText,
            LocalizedString infoText,
            LocalizedString checkbox,
            Action onLeft,
            bool checkboxDefaultValue,
            bool checkboxInteractable,
            LocalizedString rightText = null,
            Action onRight = null)
        {
            headerLocalized = header;
            descriptionLocalized = description;
            leftButtonLocalized = leftText;
            rightButtonLocalized = rightText;
            infoTipLocalized = infoText;
            checkboxLabelLocalized = checkbox;

            actionLeft = onLeft;
            actionRight = onRight;
            
            SetupChekckbox(checkboxDefaultValue, checkboxInteractable);
            
            infoTipText.style.display = DisplayStyle.Flex;
            checkboxContainer.style.display = DisplayStyle.Flex;

            UpdateLocalizedTexts();

            rightButton.style.display = rightText != null ? DisplayStyle.Flex : DisplayStyle.None;

            style.display = DisplayStyle.Flex;
        }


        public void ShowStandardPopup(
            LocalizedString header,
            LocalizedString description,
            LocalizedString leftText,
            Action onLeft,
            LocalizedString rightText = null,
            Action onRight = null)
        {
            headerLocalized = header;
            descriptionLocalized = description;
            leftButtonLocalized = leftText;
            rightButtonLocalized = rightText;

            actionLeft = onLeft;
            actionRight = onRight;

            UpdateLocalizedTexts();

            infoTipText.style.display = DisplayStyle.None;
            checkboxContainer.style.display = DisplayStyle.None;

            if (rightButton != null)
                rightButton.style.display = rightText != null ? DisplayStyle.Flex : DisplayStyle.None;

            style.display = DisplayStyle.Flex;
        }


        public void Hide()
        {
            style.display = DisplayStyle.None;
        }
        
        public void SetupChekckbox(bool defaultValue, bool interactable)
        {
            if (checkboxToggle != null)
            {
                checkboxToggle.value = defaultValue;
                checkboxToggle.SetEnabled(interactable);
            }
        }
        
        private void OnLeftClicked()
        {
            Hide();
            actionLeft?.Invoke();
        }

        private void OnRightClicked()
        {
            Hide();
            actionRight?.Invoke();
        }

        private void UpdateLocalizedTexts()
        {
            if (headerLabel != null && headerLocalized != null)
                headerLabel.text = headerLocalized.GetLocalizedString();
            if (descriptionText != null && descriptionLocalized != null)
                descriptionText.text = descriptionLocalized.GetLocalizedString();
            if (leftButton != null && leftButtonLocalized != null)
                leftButton.text = leftButtonLocalized.GetLocalizedString();
            if (rightButton != null && rightButtonLocalized != null)
                rightButton.text = rightButtonLocalized.GetLocalizedString();
            if (infoTipText != null && infoTipLocalized != null)
                infoTipText.text = infoTipLocalized.GetLocalizedString();
            if (checkboxLabel != null && checkboxLabelLocalized != null)
                checkboxLabel.text = checkboxLabelLocalized.GetLocalizedString();
        }
        
    }
}
