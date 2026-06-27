using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VR_Koni.Features.Study;

namespace VR_Koni.SDF.Raymarching.Scripts
{
    [UxmlElement]
    public partial class CutoutViewer : VisualElement
    {
        private const string BUTTON_UXML_PATH = "UI/CutoutViewer/CutoutViewer";
        private const string FULLSCREEN_UXML_PATH = "UI/CutoutViewer/CutoutViewerFullscreen";

        private VisualElement buttonContainer;
        private Button openViewerButton;
        private VisualElement fullscreenContainer;

        private Image fullscreenImageElement;
        private SimpleViewer sceneController;
        private bool isDragging;

        private Transform cutoutTarget;

        private RayMarchHelper rayMarchHelper;
        private MeshRenderer columnRenderer;

        public CutoutViewer()
        {
            RegisterCallback<AttachToPanelEvent>(OnAttach);
            RegisterCallback<DetachFromPanelEvent>(OnDetach);
        }

        private void OnAttach(AttachToPanelEvent evt)
        {
            if (!Application.isPlaying) return;

            AddVisualElements();
        }

        private void OnDetach(DetachFromPanelEvent evt)
        {
            if (fullscreenContainer != null)
            {
                fullscreenContainer.UnregisterCallback<KeyDownEvent>(OnFullscreenKeyDown);

                if (fullscreenImageElement != null)
                {
                    fullscreenImageElement.UnregisterCallback<PointerDownEvent>(OnPointerDown);
                    fullscreenImageElement.UnregisterCallback<PointerMoveEvent>(OnPointerMove);
                    fullscreenImageElement.UnregisterCallback<PointerUpEvent>(OnPointerUp);
                    fullscreenImageElement.UnregisterCallback<WheelEvent>(OnWheel);
                }
            }
        }

        private void AddVisualElements()
        {
            if (buttonContainer != null) return;

            VisualTreeAsset buttonTree = Resources.Load<VisualTreeAsset>(BUTTON_UXML_PATH);
            if (buttonTree == null)
            {
                Debug.LogError($"CutoutViewer: Failed to load UXML at Resources/{BUTTON_UXML_PATH}.uxml");
                return;
            }

            buttonTree.CloneTree(this);

            buttonContainer = this.Q<VisualElement>("ButtonContainer");
            openViewerButton = this.Q<Button>("OpenViewerButton");
            openViewerButton.clicked += OnOpenViewerClicked;
        }

        private void OnOpenViewerClicked()
        {
            StudyLogger.Log(StudyEventType.UIInteraction, "action=cutout_viewer_opened");
            SetFullscreenImage(RenderTexture);
        }

        public void DisableButton()
        {
            style.display = DisplayStyle.None;
        }

        public void EnableButton()
        {
            style.display = DisplayStyle.Flex;
        }

        private void SetFullscreenImage(RenderTexture texture)
        {
            if (sceneController == null)
            {
                sceneController = Object.FindFirstObjectByType<SimpleViewer>();
            }
            if (sceneController != null) sceneController.SetViewActive(true);

            if (cutoutTarget == null)
            {
                cutoutTarget = GameObject.Find("CutoutViewer/CutoutParent/Cutout")?.transform;
            }

            if (rayMarchHelper == null)
            {
                GameObject rayMarchingVolumeObject = GameObject.Find("CutoutViewer/RayMarchingVolume");
                rayMarchHelper = rayMarchingVolumeObject?.GetComponent<RayMarchHelper>();
                if (rayMarchHelper == null)
                {
                    Debug.LogWarning("CutoutViewer: No RayMarchHelper found in scene.");
                }
            }

            if (rayMarchHelper != null)
            {
                rayMarchHelper.RenderOnlyObject2();
            }

            SetInteractionActive(cutoutTarget, true);
            SetInteractionActive(GameObject.Find("CutoutViewer/RayMarchingVolume/Donut")?.transform, false);
            sceneController.SetTarget(cutoutTarget, resetOrbit: true);

            GameObject columnObject = GameObject.Find("Column");
            if (columnObject != null)
            {
                columnRenderer = columnObject.GetComponentInChildren<MeshRenderer>(true);
                if (columnRenderer != null)
                {
                    columnRenderer.enabled = true;
                }
            }

            if (fullscreenContainer == null)
            {
                BuildFullscreenOverlay();
            }

            if (fullscreenContainer == null) return;

            fullscreenImageElement.image = texture;
            fullscreenImageElement.scaleMode = ScaleMode.ScaleToFit;
            fullscreenContainer.style.display = DisplayStyle.Flex;
            fullscreenContainer.Focus();
        }

        private void BuildFullscreenOverlay()
        {
            UIDocument uiDocument = Object.FindFirstObjectByType<UIDocument>();
            if (uiDocument == null)
            {
                Debug.LogError("CutoutViewer: No UIDocument found in scene");
                return;
            }

            VisualTreeAsset fullscreenTree = Resources.Load<VisualTreeAsset>(FULLSCREEN_UXML_PATH);
            if (fullscreenTree == null)
            {
                Debug.LogError($"CutoutViewer: Failed to load UXML at Resources/{FULLSCREEN_UXML_PATH}.uxml");
                return;
            }

            VisualElement root = uiDocument.rootVisualElement;
            fullscreenTree.CloneTree(root);

            fullscreenContainer = root.Q<VisualElement>("FullscreenContainer");
            fullscreenImageElement = fullscreenContainer.Q<Image>("fullscreenImage");
            Button fullscreenCloseButton = fullscreenContainer.Q<Button>("fullscreenCloseButton");

            fullscreenCloseButton.clicked += CloseView;

            fullscreenImageElement.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            fullscreenImageElement.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            fullscreenImageElement.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            fullscreenImageElement.RegisterCallback<WheelEvent>(OnWheel, TrickleDown.TrickleDown);

            fullscreenContainer.RegisterCallback<KeyDownEvent>(OnFullscreenKeyDown);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.button == 0)
            {
                isDragging = true;
                fullscreenImageElement.CapturePointer(evt.pointerId);
                evt.StopPropagation();
            }
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (isDragging && sceneController != null)
            {
                sceneController.OrbitCamera(evt.deltaPosition);
            }
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (isDragging && evt.button == 0)
            {
                isDragging = false;
                fullscreenImageElement.ReleasePointer(evt.pointerId);
                evt.StopPropagation();
            }
        }

        private void OnWheel(WheelEvent evt)
        {
            if (sceneController != null)
            {
                sceneController.ZoomCamera(evt.delta.y);
                evt.StopPropagation();
            }
        }

        private void OnFullscreenKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape)
            {
                CloseView();
            }
        }

        private void CloseView()
        {
            fullscreenContainer.style.display = DisplayStyle.None;
            if (sceneController != null)
            {
                sceneController.SetViewActive(false);
            }
            if (rayMarchHelper != null)
            {
                rayMarchHelper.RenderBoth();
            }
            if (columnRenderer != null)
            {
                columnRenderer.enabled = false;
            }
        }

        [UxmlAttribute]
        public RenderTexture RenderTexture { get; set; }

        private void SetInteractionActive(Transform target, bool active)
        {
            if (target == null) return;

            Collider[] colliders = target.GetComponentsInChildren<Collider>(true);

            foreach (Collider collider in colliders)
            {
                collider.enabled = active;
            }

            XRGrabInteractable[] interactables = target.GetComponentsInChildren<
                XRGrabInteractable>(true);

            foreach (XRGrabInteractable interactable in interactables)
            {
                interactable.enabled = active;
            }
        }
    }
}
