using UnityEngine;
using UnityEngine.UIElements;

namespace VR_Koni.GUI
{
    [RequireComponent(typeof(UIDocument))]
    public class UIPanelSettingsSwitcher : MonoBehaviour
    {
        [SerializeField] private PanelSettings screenSpacePanelSettings;
        [SerializeField] private PanelSettings worldSpacePanelSettings;
        private UIDocument uiDocument;

        private void Awake()
        {
            uiDocument = GetComponent<UIDocument>();
            PresenceManager.OnPresenceChanged += OnPresenceChanged;
            OnPresenceChanged(PresenceManager.Instance.IsUserPresent);
        }

        private void OnDestroy()
        {
            PresenceManager.OnPresenceChanged -= OnPresenceChanged;
        }
        
        private void OnPresenceChanged(bool isPresent)
        {
            if (isPresent)
            {
                uiDocument.panelSettings = worldSpacePanelSettings;
                VisualElement root = uiDocument.rootVisualElement;
                root.style.width = 1920;
                root.style.height = 1080;
            }
            else
            {
                uiDocument.panelSettings = screenSpacePanelSettings;
                VisualElement root = uiDocument.rootVisualElement;
                root.style.top = 0;
                root.style.bottom = 0;
                root.style.left = 0;
                root.style.right = 0;
                root.style.width = StyleKeyword.Auto;
                root.style.height = StyleKeyword.Auto;
            }
        }
        
    }
}
