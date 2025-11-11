using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Popup;

namespace VR_Koni.Examples.UIToolkit
{
    [RequireComponent(typeof(UIDocument))]
    public class PopupViewExample : MonoBehaviour
    {
        private UIDocument uiDocument;
        private PopupView examplePopup;
        private PopupView embeddedPopup;
        private Label statusLabel;

        private void OnEnable()
        {
            uiDocument = GetComponent<UIDocument>();
            if (uiDocument == null)
            {
                Debug.LogError("PopupViewExample: UIDocument component not found");
                return;
            }

            VisualElement root = uiDocument.rootVisualElement;

            examplePopup = root.Q<PopupView>("ExamplePopup");
            embeddedPopup = root.Q<PopupView>("EmbeddedPopup");
            statusLabel = root.Q<Label>("StatusLabel");

            Button simpleButton = root.Q<Button>("ShowSimplePopup");
            Button twoButtonButton = root.Q<Button>("ShowTwoButtonPopup");
            Button directUsageButton = root.Q<Button>("ShowDirectUsage");
            Button toggleEmbeddedButton = root.Q<Button>("ToggleEmbeddedPopup");

            if (simpleButton != null)
                simpleButton.clicked += ShowSimplePopup;
            if (twoButtonButton != null)
                twoButtonButton.clicked += ShowTwoButtonPopup;
            if (directUsageButton != null)
                directUsageButton.clicked += ShowDirectUsagePopup;
            if (toggleEmbeddedButton != null)
                toggleEmbeddedButton.clicked += ToggleEmbeddedPopup;

            if (embeddedPopup != null)
            {
                embeddedPopup.style.display = DisplayStyle.None;
                if (embeddedPopup.leftButton != null)
                    embeddedPopup.leftButton.clicked += () => HideEmbeddedPopup();
                if (embeddedPopup.rightButton != null)
                    embeddedPopup.rightButton.clicked += () => 
                    {
                        HideEmbeddedPopup();
                        UpdateStatus("Embedded popup: User accepted");
                    };
            }
        }

        private void ShowSimplePopup()
        {
            if (examplePopup == null)
            {
                Debug.LogError("ExamplePopup not found in UXML");
                return;
            }

            examplePopup.HeaderText = "Information";
            examplePopup.DescriptionText = "This is a simple popup with only one button.\n\nClick OK to close.";
            examplePopup.LeftButtonText = "OK";
            examplePopup.RightButtonText = "";
            examplePopup.style.display = DisplayStyle.Flex;

            if (examplePopup.leftButton != null)
            {
                examplePopup.leftButton.clicked -= OnSimplePopupClosed;
                examplePopup.leftButton.clicked += OnSimplePopupClosed;
            }

            UpdateStatus("Simple popup shown (one button)");
        }

        private void ShowTwoButtonPopup()
        {
            if (examplePopup == null) return;

            examplePopup.HeaderText = "Confirmation Required";
            examplePopup.DescriptionText = "This popup has two buttons.\n\nDo you want to proceed with this action?";
            examplePopup.LeftButtonText = "Cancel";
            examplePopup.RightButtonText = "Confirm";
            examplePopup.style.display = DisplayStyle.Flex;

            if (examplePopup.leftButton != null)
            {
                examplePopup.leftButton.clicked -= OnCancelled;
                examplePopup.leftButton.clicked += OnCancelled;
            }
            if (examplePopup.rightButton != null)
            {
                examplePopup.rightButton.clicked -= OnConfirmed;
                examplePopup.rightButton.clicked += OnConfirmed;
                examplePopup.rightButton.style.display = DisplayStyle.Flex;
            }

            UpdateStatus("Two-button popup shown");
        }

        private void ShowDirectUsagePopup()
        {
            PopupView directPopup = new PopupView();
            
            VisualElement root = uiDocument.rootVisualElement;
            while (root.parent != null)
                root = root.parent;
            
            root.Add(directPopup);

            directPopup.HeaderText = "Direct Usage Example";
            directPopup.DescriptionText = "This popup was created programmatically without using the UXML instance.\n\nYou can create PopupView instances anywhere in your code.";
            directPopup.LeftButtonText = "Close";
            directPopup.RightButtonText = "";
            directPopup.style.display = DisplayStyle.Flex;

            if (directPopup.leftButton != null)
            {
                directPopup.leftButton.clicked += () => 
                {
                    directPopup.RemoveFromHierarchy();
                    UpdateStatus("Direct popup closed and removed");
                };
            }

            UpdateStatus("Direct usage popup shown");
        }

        private void OnSimplePopupClosed()
        {
            if (examplePopup != null)
                examplePopup.style.display = DisplayStyle.None;
            UpdateStatus("Simple popup was closed");
        }

        private void OnCancelled()
        {
            if (examplePopup != null)
                examplePopup.style.display = DisplayStyle.None;
            UpdateStatus("User clicked CANCEL");
        }

        private void OnConfirmed()
        {
            if (examplePopup != null)
                examplePopup.style.display = DisplayStyle.None;
            UpdateStatus("User clicked CONFIRM");
        }


        private void UpdateStatus(string message)
        {
            if (statusLabel != null)
                statusLabel.text = $"Status: {message}";
            Debug.Log($"PopupViewExample: {message}");
        }

        private void ToggleEmbeddedPopup()
        {
            if (embeddedPopup == null) return;

            bool isVisible = embeddedPopup.style.display == DisplayStyle.Flex;
            
            if (isVisible)
            {
                HideEmbeddedPopup();
            }
            else
            {
                embeddedPopup.style.display = DisplayStyle.Flex;
                UpdateStatus("Embedded popup shown (via UXML properties)");
            }
        }

        private void HideEmbeddedPopup()
        {
            if (embeddedPopup != null)
                embeddedPopup.style.display = DisplayStyle.None;
            UpdateStatus("Embedded popup closed");
        }
    }
}
