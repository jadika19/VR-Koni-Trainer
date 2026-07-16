using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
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
        [SerializeField] private float scrollSpeed = 800f;
        [SerializeField] private float scrollDeadzone = 0.15f;
        private UIDocument uiDocument;
        private UIManager uiManager;
        private bool? pendingWorldSpaceStyle;

        private IPlatformService platformService;

        private static InputAction leftThumbstick;
        private static InputAction rightThumbstick;
        private static int activeSwitcherCount;
        private static ScrollView hoveredScrollView;
        private static readonly List<LocomotionProvider> locomotionProviders = new();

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
            RegisterScrollViewsForThumbstickScrolling();
            AcquireThumbstickInput();
        }

        private void OnDisable()
        {
            RuntimeDisplayMode.OnWorldSpaceConsultationRoomChanged -= StartPanelSwitch;

            if (uiManager != null)
                uiManager.VisualTreeReady -= OnVisualTreeReady;
            pendingWorldSpaceStyle = null;

            ReleaseThumbstickInput();
        }

        private void Update()
        {
            ApplyThumbstickScroll();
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
            RegisterScrollViewsForThumbstickScrolling();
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

        private void RegisterScrollViewsForThumbstickScrolling()
        {
            VisualElement root = uiDocument.rootVisualElement;
            if (root == null)
                return;

            root.Query<ScrollView>().ForEach(scrollView =>
            {
                scrollView.RegisterCallback<PointerEnterEvent>(_ => SetHoveredScrollView(scrollView));
                scrollView.RegisterCallback<PointerLeaveEvent>(_ => SetHoveredScrollView(null, scrollView));
            });
        }

        private static void SetHoveredScrollView(ScrollView scrollView, ScrollView onlyIfCurrent = null)
        {
            if (onlyIfCurrent != null && hoveredScrollView != onlyIfCurrent)
                return;

            if (hoveredScrollView == scrollView)
                return;

            bool wasHovering = hoveredScrollView != null;
            hoveredScrollView = scrollView;
            bool isHovering = hoveredScrollView != null;

            if (isHovering != wasHovering)
                SetLocomotionEnabled(!isHovering);
        }

        private static void SetLocomotionEnabled(bool enabled)
        {
            locomotionProviders.Clear();
            locomotionProviders.AddRange(FindObjectsByType<LocomotionProvider>(FindObjectsSortMode.None));
            foreach (LocomotionProvider provider in locomotionProviders)
                provider.enabled = enabled;
        }

        private static void AcquireThumbstickInput()
        {
            activeSwitcherCount++;
            if (leftThumbstick != null)
                return;

            leftThumbstick = new InputAction(type: InputActionType.Value,
                binding: "<XRController>{LeftHand}/thumbstick", expectedControlType: "Vector2");
            rightThumbstick = new InputAction(type: InputActionType.Value,
                binding: "<XRController>{RightHand}/thumbstick", expectedControlType: "Vector2");
            leftThumbstick.Enable();
            rightThumbstick.Enable();
        }

        private static void ReleaseThumbstickInput()
        {
            activeSwitcherCount--;
            if (activeSwitcherCount > 0)
                return;

            leftThumbstick?.Disable();
            rightThumbstick?.Disable();
            leftThumbstick = null;
            rightThumbstick = null;
            hoveredScrollView = null;
        }

        private void ApplyThumbstickScroll()
        {
            if (hoveredScrollView == null || leftThumbstick == null)
                return;

            if (hoveredScrollView.panel == null || hoveredScrollView.panel != uiDocument.rootVisualElement?.panel)
                return;

            float leftY = leftThumbstick.ReadValue<Vector2>().y;
            float rightY = rightThumbstick.ReadValue<Vector2>().y;
            float y = Mathf.Abs(leftY) > Mathf.Abs(rightY) ? leftY : rightY;

            if (Mathf.Abs(y) < scrollDeadzone)
                return;

            Vector2 offset = hoveredScrollView.scrollOffset;
            offset.y -= y * scrollSpeed * Time.deltaTime;
            hoveredScrollView.scrollOffset = offset;
        }
    }
}
