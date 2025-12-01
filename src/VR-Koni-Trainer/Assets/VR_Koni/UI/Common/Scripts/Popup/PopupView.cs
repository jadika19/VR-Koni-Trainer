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
        public static readonly string headerUssClassName = "popup-view__header";
        public static readonly string descriptionUssClassName = "popup-view__description";
        public static readonly string buttonsUssClassName = "popup-view__buttons";
        public static readonly string leftButtonUssClassName = "popup-view__left-button";
        public static readonly string rightButtonUssClassName = "popup-view__right-button";
        public static readonly string progressBarUssClassName = "popup-view__progress-bar";
        public static readonly string progressBarContainerUssClassName = "popup-view__progress-bar-container";

        private VisualElement overlay;
        private VisualElement container;
        private Label headerLabel;
        private TextElement descriptionText;
        private VisualElement buttonsContainer;
        private VisualElement progressBarContainer;
        private ProgressBar progressBar;
        
        public Button leftButton { get; private set; }
        public Button rightButton { get; private set; }
        public ProgressBar ProgressBar => progressBar;

        private Action actionLeft;
        private Action actionRight;

        private LocalizedString headerLocalized;
        private LocalizedString descriptionLocalized;
        private LocalizedString leftButtonLocalized;
        private LocalizedString rightButtonLocalized;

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

            progressBarContainer = new VisualElement();
            progressBarContainer.AddToClassList(progressBarContainerUssClassName);
            progressBarContainer.style.display = DisplayStyle.None;
            container.Add(progressBarContainer);

            progressBar = new ProgressBar();
            progressBar.AddToClassList(progressBarUssClassName);
            progressBar.value = 0;
            progressBar.lowValue = 0;
            progressBar.highValue = 100;
            progressBarContainer.Add(progressBar);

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

        public void Show(
            LocalizedString header,
            LocalizedString description,
            LocalizedString leftText,
            Action onLeft,
            LocalizedString rightText = null,
            Action onRight = null,
            bool showProgressBar = false)
        {
            headerLocalized = header;
            descriptionLocalized = description;
            leftButtonLocalized = leftText;
            rightButtonLocalized = rightText;

            actionLeft = onLeft;
            actionRight = onRight;

            UpdateLocalizedTexts();

            if (leftButton != null)
                leftButton.style.display = leftText != null ? DisplayStyle.Flex : DisplayStyle.None;

            if (rightButton != null)
                rightButton.style.display = rightText != null ? DisplayStyle.Flex : DisplayStyle.None;

            if (progressBarContainer != null)
                progressBarContainer.style.display = showProgressBar ? DisplayStyle.Flex : DisplayStyle.None;

            if (progressBar != null && showProgressBar)
            {
                progressBar.value = 0;
                progressBar.title = "";
            }

            style.display = DisplayStyle.Flex;
        }

        public void UpdateProgress(float value, string title = null)
        {
            if (progressBar != null)
            {
                progressBar.value = value;
                progressBar.title = title ?? string.Empty;
            }
        }

        public void Hide()
        {
            style.display = DisplayStyle.None;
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
        }
    }
}
