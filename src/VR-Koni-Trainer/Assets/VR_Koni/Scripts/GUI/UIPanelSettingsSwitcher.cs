using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using VR_Koni.Core.Services;
using VR_Koni.Infrastructure.Services;
using VR_Koni.UI.Base;

namespace VR_Koni.GUI

{
    [RequireComponent(typeof(UIDocument))]
    public class UIPanelSettingsSwitcher : MonoBehaviour
    {
        [SerializeField] private PanelSettings screenSpacePanelSettings;
        [SerializeField] private PanelSettings worldSpacePanelSettings;
        [SerializeField] private PanelSettings tabletPanelSettings;
        private UIDocument uiDocument;
        private UIManager uiManager;
        private bool? pendingWorldSpaceStyle;

        private IPlatformService platformService;

        [Inject]
        public void Construct(IPlatformService platformService)
        {
            this.platformService = platformService;
        }

        private void Awake()
        {
            uiDocument = GetComponent<UIDocument>();
            uiManager = GetComponent<UIManager>();
        }

        // Apply initial state here, not in Awake — UIDocument creates its panel in OnEnable,
        // so rootVisualElement is valid only after all OnEnable calls have run.
        // We rely on component order: UIDocument.OnEnable runs before this component's OnEnable.
        private void OnEnable()
        {
            RuntimeDisplayMode.OnWorldSpaceConsultationRoomChanged += StartPanelSwitch;

            if (uiManager != null)
                uiManager.VisualTreeReady += OnVisualTreeReady;

            StartPanelSwitch(GetDesiredPanelMode());
        }

        private void OnDisable()
        {
            RuntimeDisplayMode.OnWorldSpaceConsultationRoomChanged -= StartPanelSwitch;

            if (uiManager != null)
                uiManager.VisualTreeReady -= OnVisualTreeReady;
            pendingWorldSpaceStyle = null;
        }

        private static bool GetDesiredPanelMode()
        {
            return RuntimeDisplayMode.UseWorldSpaceConsultationRoom;
        }

        private void StartPanelSwitch(bool useWorldSpace)
        {
            PanelSettings targetSettings;

            if (useWorldSpace)
            {
                targetSettings = worldSpacePanelSettings;
                pendingWorldSpaceStyle = true;
            }
            else
            {
                targetSettings = platformService?.Scenario switch
                {
                    RuntimeScenario.PcOnly => screenSpacePanelSettings,
                    RuntimeScenario.TabletOnly => tabletPanelSettings,
                    RuntimeScenario.PcWithVR => screenSpacePanelSettings,
                    RuntimeScenario.QuestOnly => worldSpacePanelSettings,
                    _ => screenSpacePanelSettings
                };
                pendingWorldSpaceStyle = (platformService?.Scenario == RuntimeScenario.QuestOnly);
            }

            ApplyPanelSettings(targetSettings);
        }

        private void ApplyPanelSettings(PanelSettings settingsToApply)
        {
            if (settingsToApply != null && uiDocument.panelSettings != settingsToApply)
                uiDocument.panelSettings = settingsToApply;

            uiManager?.Reinitialize();
            ApplyPendingStyles();
        }

        private void OnVisualTreeReady()
        {
            ApplyPendingStyles();
        }

        private void ApplyPendingStyles()
        {
            if (!pendingWorldSpaceStyle.HasValue)
                return;

            VisualElement root = uiDocument.rootVisualElement;
            if (root?.panel == null)
                return;

            ApplyStyles(root, pendingWorldSpaceStyle.Value);
        }

        private static void ApplyStyles(VisualElement root, bool useWorldSpace)
        {
            if (root == null) return;

            if (useWorldSpace)
            {
                root.style.width = 1920;
                root.style.height = 1080;
            }
            else
            {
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
