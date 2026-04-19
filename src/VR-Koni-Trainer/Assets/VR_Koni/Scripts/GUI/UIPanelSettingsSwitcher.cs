using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.UI.Base;

namespace VR_Koni.GUI
{
    [RequireComponent(typeof(UIDocument))]
    public class UIPanelSettingsSwitcher : MonoBehaviour
    {
        [SerializeField] private PanelSettings screenSpacePanelSettings;
        [SerializeField] private PanelSettings worldSpacePanelSettings;
        private UIDocument uiDocument;
        private UIManager uiManager;
        private bool? pendingPresenceStyle;

        private void Awake()
        {
            uiDocument = GetComponent<UIDocument>();
            uiManager  = GetComponent<UIManager>();
        }

        // Apply initial state here, not in Awake — UIDocument creates its panel in OnEnable,
        // so rootVisualElement is valid only after all OnEnable calls have run.
        // We rely on component order: UIDocument.OnEnable runs before this component's OnEnable.
        private void OnEnable()
        {
            PresenceManager.OnPresenceChanged += OnPresenceChanged;
            if (uiManager != null)
                uiManager.VisualTreeReady += OnVisualTreeReady;

            StartPanelSwitch(PresenceManager.Instance.IsUserPresent);
        }

        private void OnDisable()
        {
            PresenceManager.OnPresenceChanged -= OnPresenceChanged;
            if (uiManager != null)
                uiManager.VisualTreeReady -= OnVisualTreeReady;
            pendingPresenceStyle = null;
        }

        // Fired from PresenceManager.Update. UIManager owns the visual-tree readiness check,
        // so panel switching does not need frame-delay based rebinding.
        private void OnPresenceChanged(bool isPresent)
        {
            StartPanelSwitch(isPresent);
        }

        private void StartPanelSwitch(bool isPresent)
        {
            PanelSettings targetSettings = isPresent ? worldSpacePanelSettings : screenSpacePanelSettings;
            pendingPresenceStyle = isPresent;

            if (targetSettings != null && uiDocument.panelSettings != targetSettings)
                uiDocument.panelSettings = targetSettings;

            uiManager?.Reinitialize();
            ApplyPendingStyles();
        }

        private void OnVisualTreeReady()
        {
            ApplyPendingStyles();
        }

        private void ApplyPendingStyles()
        {
            if (!pendingPresenceStyle.HasValue)
                return;

            VisualElement root = uiDocument.rootVisualElement;
            if (root?.panel == null)
                return;

            ApplyStyles(root, pendingPresenceStyle.Value);
        }

        private static void ApplyStyles(VisualElement root, bool isPresent)
        {
            if (root == null) return;

            if (isPresent)
            {
                root.style.width  = 1920;
                root.style.height = 1080;
            }
            else
            {
                root.style.top    = 0;
                root.style.bottom = 0;
                root.style.left   = 0;
                root.style.right  = 0;
                root.style.width  = StyleKeyword.Auto;
                root.style.height = StyleKeyword.Auto;
            }
        }
    }
}
