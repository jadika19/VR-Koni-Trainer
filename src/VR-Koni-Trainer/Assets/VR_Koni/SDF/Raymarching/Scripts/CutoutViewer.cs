using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VR_Koni.Core;
using VR_Koni.Features.Study;

namespace VR_Koni.SDF.Raymarching.Scripts
{
    [UxmlElement]
    public partial class CutoutViewer : VisualElement
    {
        private VisualElement buttonContainer;
        private Button openViewerButton;
        private VisualElement fullscreenContainer;
        
        private Image fullscreenImageElement;
        private SimpleViewer sceneController;
        private bool isDragging;
        
        private Transform cutoutTarget;

        private LocalizedString openViewerButtonLocalized;

        private RayMarchHelper rayMarchHelper;
        private MeshRenderer columnRenderer;

        public CutoutViewer()
        {
            SetupLocalization();
            RegisterCallback<AttachToPanelEvent>(OnAttach);
            RegisterCallback<DetachFromPanelEvent>(OnDetach);
        }
        
        private void OnAttach(AttachToPanelEvent evt)
        {
            if (!Application.isPlaying) return;

            AddVisualElements();
            openViewerButtonLocalized.StringChanged += UpdateOpenViewerButtonLabel;
            openViewerButtonLocalized.RefreshString();
        }
        
        private void OnDetach(DetachFromPanelEvent evt)
        {
            openViewerButtonLocalized.StringChanged -= UpdateOpenViewerButtonLabel;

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
            if (buttonContainer == null)
            {
                buttonContainer = new VisualElement();
                buttonContainer.AddToClassList("cutout-button-container");
            
                openViewerButton = new Button();
                openViewerButton.AddToClassList("button");
                openViewerButton.AddToClassList("title");
                openViewerButton.AddToClassList("cutout-viewer-button");
                openViewerButton.clicked += () =>
                {
                    StudyLogger.Log(StudyEventType.UIInteraction, "action=cutout_viewer_opened");
                    SetFullscreenImage(RenderTexture);
                };
                buttonContainer.Add(openViewerButton);
                Add(buttonContainer);
            }
        }

        private void UpdateOpenViewerButtonLabel(string localizedText)
        {
            if (openViewerButton == null) return;

            openViewerButton.text = localizedText;
        }

        public void DisableButton()
        {
            buttonContainer.parent.style.display = DisplayStyle.None;
        }

        public void EnableButton()
        {
            buttonContainer.parent.style.display = DisplayStyle.Flex;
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
                fullscreenContainer = new VisualElement
                {
                    focusable = true,
                    tabIndex = 0
                };
                fullscreenContainer.AddToClassList("cutout-viewer-fullscreen-container");

                Image fullscreenImage = new Image
                {
                    image = texture,
                    scaleMode = ScaleMode.ScaleToFit,
                    name = "fullscreenImage",
                    pickingMode = PickingMode.Position
                };
                fullscreenImage.AddToClassList("cutout-viewer-fullscreen-image");

                fullscreenImageElement = fullscreenImage;

                fullscreenImageElement.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
                fullscreenImageElement.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
                fullscreenImageElement.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
                fullscreenImageElement.RegisterCallback<WheelEvent>(OnWheel, TrickleDown.TrickleDown);

                fullscreenContainer.Add(fullscreenImage);

                Button fullscreenCloseButton = new Button(CloseView)
                {
                    name = "fullscreenCloseButton"
                };
                fullscreenCloseButton.AddToClassList("fullscreen-close-button");
                fullscreenCloseButton.AddToClassList("button");
                fullscreenContainer.Add(fullscreenCloseButton);

                UIDocument uiDocument = Object.FindFirstObjectByType<UIDocument>();
                if (uiDocument == null)
                {
                    Debug.LogError("CutoutViewer: No UIDocument found in scene");
                }

                StyleSheet cutoutViewerStyleSheet = FindCutoutViewerStyleSheet(this);
                if (cutoutViewerStyleSheet != null)
                {
                    fullscreenContainer.styleSheets.Add(cutoutViewerStyleSheet);
                }

                uiDocument.rootVisualElement.Add(fullscreenContainer);
                fullscreenContainer.style.display = DisplayStyle.Flex;
                fullscreenContainer.Focus();
                
                fullscreenContainer.RegisterCallback<KeyDownEvent>(OnFullscreenKeyDown);
            }
            else
            {
                Image fullscreenImage = fullscreenContainer.Q<Image>("fullscreenImage");
                fullscreenImage.image = texture;
                fullscreenImage.scaleMode = ScaleMode.ScaleToFit;
                fullscreenContainer.style.display = DisplayStyle.Flex;
                fullscreenContainer.Focus();
            }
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

        private void SetupLocalization()
        {
            openViewerButtonLocalized = new LocalizedString
            {
                TableReference = ProjectConstants.StringTableOperation,
                TableEntryReference = "Viewer.Cutout.Label"
            };
        }
        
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

        private static StyleSheet FindCutoutViewerStyleSheet(VisualElement element)
        {
            VisualElement current = element;
            while (current != null)
            {
                for (int i = 0; i < current.styleSheets.count; i++)
                {
                    StyleSheet styleSheet = current.styleSheets[i];
                    if (styleSheet != null && styleSheet.name == "CutoutViewer")
                    {
                        return styleSheet;
                    }
                }

                current = current.parent;
            }

            return null;
        }
    }
}
