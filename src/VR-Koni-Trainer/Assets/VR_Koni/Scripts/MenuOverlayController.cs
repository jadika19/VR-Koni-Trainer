using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VR_Koni.GUI;

namespace VR_Koni
{
    public class MenuOverlayController : MonoBehaviour
    {
        [SerializeField] public GameObject[] elementsToDescribe; 
        [SerializeField] public string[] descriptions; 
        [SerializeField] public GameObject overlayPanel; 
        [SerializeField] public TextMeshProUGUI descriptionText; 
        [SerializeField] public Button nextButton; 
        [SerializeField] public Button backButton;
        [SerializeField] public Button closeButton;
        [SerializeField] public Button skipButton;
        [SerializeField] public RectTransform arrowImage; 
        [SerializeField] public Color highlightColor; // Color to highlight the button
        private int currentElementIndex = 0;
        private Color originalColor;
        private Toggle previousButton;
        private float arrowScaleFactor = 2.5f;
        
        void Start()
        {
            // Ensure overlay panel and components are active initially
            overlayPanel.SetActive(true);
            descriptionText.gameObject.SetActive(true);
            nextButton.gameObject.SetActive(true);
            backButton.gameObject.SetActive(currentElementIndex > 0);
            closeButton.gameObject.SetActive(false);
            skipButton.gameObject.SetActive(true);
            arrowImage.gameObject.SetActive(true);

            nextButton.onClick.AddListener(ShowNextElement);
            backButton.onClick.AddListener(ShowPreviousElement);
            closeButton.onClick.AddListener(CloseOverlay);
            skipButton.onClick.AddListener(SkipOverlay);
            
            // Force canvas update before showing the first element
            Canvas.ForceUpdateCanvases();
            ShowElement(0);
            
        }

        public void ShowElement(int index)
        {
            if (index < 0 || index >= elementsToDescribe.Length)
                return;
        
            if (previousButton != null)
            {
                previousButton.image.color = originalColor;
            }
            
            descriptionText.text = descriptions[index];
        
            RectTransform elementRect = elementsToDescribe[index].GetComponent<RectTransform>();
            
            Vector3 elementPosition = elementRect.position;
        
            PositionArrow(elementPosition);
        
            // Highlight the button
            var button = elementsToDescribe[index].GetComponentInChildren<Toggle>();
            if (button != null)
            {
                originalColor = button.image.color;
                button.image.color = highlightColor;
                previousButton = button;
            }
            else
            {
                    Debug.LogWarning($"Button component not found directly on element {index}. Trying to find in children...");
            }
        
            backButton.gameObject.SetActive(index > 0);
            closeButton.gameObject.SetActive(index == elementsToDescribe.Length - 1);
        }
    
        void PositionArrow(Vector3 targetPosition)
        {
            // Calculate the direction from the overlay to the target position
            Vector3 direction = targetPosition - overlayPanel.transform.position;
            float distance = direction.magnitude;
            direction.Normalize();

            // Position the arrow to start at the overlay and point to the target
            arrowImage.position = overlayPanel.transform.position + direction * distance / (float)1.7; // Position halfway
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            arrowImage.rotation = Quaternion.Euler(new Vector3(0, 0, angle));

            // Adjust the arrow length to match the distance
            arrowImage.sizeDelta = new Vector2(distance * arrowScaleFactor, arrowImage.sizeDelta.y);
        }

        void ShowNextElement()
        {
            currentElementIndex++;
            ShowElement(currentElementIndex);
        }
    
        void ShowPreviousElement()
        {
            // Show the previous element
            currentElementIndex--;
            if (currentElementIndex < 0)
            {
                currentElementIndex = 0;
            }
            else
            {
                ShowElement(currentElementIndex);
            }
        }
        
        void CloseOverlay()
        {
            
            GUIManager.Instance.UnloadTutorialScene();
            GUIManager.MainMenu.ShowHomeMenu();
        }
        
        void SkipOverlay()
        {
            
            GUIManager.Instance.UnloadTutorialScene();
            GUIManager.MainMenu.ShowHomeMenu();
        }
    
    }
}
