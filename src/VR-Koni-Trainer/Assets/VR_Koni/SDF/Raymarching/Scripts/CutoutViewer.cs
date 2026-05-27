using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VR_Koni.Core;

namespace VR_Koni.SDF.Raymarching.Scripts
{
    [UxmlElement]
    public partial class CutoutViewer : VisualElement
    {
        private VisualElement buttonContainer;
        private VisualElement fullscreenContainer;
        
        private Image _fullscreenImage; 
        private SimpleViewer _sceneController;
        private bool _isDragging;
        
        private Transform _cutoutTarget;
        private Transform _donutTarget;
        private bool _showingDonut;

        private LocalizedString openViewerButtonLocalized;
        private LocalizedString switchObjectButtonLocalized;

        private RayMarchHelper _rayMarchHelper;
        private MeshRenderer _columnRenderer;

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
        }
        
        private void OnDetach(DetachFromPanelEvent evt)
        {
            if (fullscreenContainer != null)
            {
                fullscreenContainer.UnregisterCallback<KeyDownEvent>(OnFullscreenKeyDown);
                
                if (_fullscreenImage != null)
                {
                    _fullscreenImage.UnregisterCallback<PointerDownEvent>(OnPointerDown);
                    _fullscreenImage.UnregisterCallback<PointerMoveEvent>(OnPointerMove);
                    _fullscreenImage.UnregisterCallback<PointerUpEvent>(OnPointerUp);
                    _fullscreenImage.UnregisterCallback<WheelEvent>(OnWheel);
                }
            }
        }
        
        private void AddVisualElements()
        {
            if (buttonContainer == null)
            {
                buttonContainer = new VisualElement();
                buttonContainer.AddToClassList("cutout-button-container");
            
                Button openViewerButton = new Button();
                openViewerButton.AddToClassList("button");
                openViewerButton.AddToClassList("title");
                openViewerButton.AddToClassList("cutout-viewer-button");
                openViewerButton.text = openViewerButtonLocalized.GetLocalizedString();
                openViewerButton.RegisterCallback<ClickEvent>(_ =>
                {
                    SetFullscreenImage(RenderTexture);
                });
                buttonContainer.Add(openViewerButton);
                Add(buttonContainer);
            }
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
            if (_sceneController == null)
            {
                _sceneController = Object.FindFirstObjectByType<SimpleViewer>();
            }
            if (_sceneController != null) _sceneController.SetViewActive(true);
            
            if (_cutoutTarget == null)
            {
                _cutoutTarget = GameObject.Find("CutoutViewer/CutoutParent/Cutout")?.transform;
            }

            if (_donutTarget == null)
            {
                _donutTarget = GameObject.Find("CutoutViewer/RayMarchingVolume/Donut")?.transform;
            }

            if (_rayMarchHelper == null)
            {
                GameObject go = GameObject.Find("CutoutViewer/RayMarchingVolume");
                _rayMarchHelper = go?.GetComponent<RayMarchHelper>();
                if (_rayMarchHelper == null)
                    Debug.LogWarning("CutoutViewer: No RayMarchHelper found in scene.");
            }

            if (_rayMarchHelper != null)
                _rayMarchHelper.RenderOnlyObject2();

            _showingDonut = false;
            SetInteractionActive(_cutoutTarget, true);
            SetInteractionActive(_donutTarget, false);
            _sceneController.SetTarget(_cutoutTarget, resetOrbit: true);

            GameObject column = GameObject.Find("Column");
            if (column != null)
            {
                _columnRenderer = column.GetComponentInChildren<MeshRenderer>(true);
                if (_columnRenderer != null)
                    _columnRenderer.enabled = true;
            }

            if (fullscreenContainer == null)
            {   
                fullscreenContainer = new VisualElement
                {
                    focusable = true,
                    tabIndex = 0,
                    style =
                    {
                        position = Position.Absolute,
                        top = 0,
                        left = 0,
                        width = Length.Percent(100),
                        height = Length.Percent(100),
                        display = DisplayStyle.Flex,
                        backgroundColor = Color.black,
                    }
                };
                
                Image fullscreenImage = new Image
                {
                    image = texture,
                    scaleMode = ScaleMode.ScaleToFit,
                    name = "fullscreenImage",
                    pickingMode = PickingMode.Position, 
                    style =
                    {
                        width = Length.Percent(100),
                        height = Length.Percent(100) 
                    }
                };
                
                _fullscreenImage = fullscreenImage;
                
                _fullscreenImage.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
                _fullscreenImage.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
                _fullscreenImage.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
                _fullscreenImage.RegisterCallback<WheelEvent>(OnWheel, TrickleDown.TrickleDown);

                fullscreenContainer.Add(fullscreenImage);
                
                Button fullscreenCloseButton = new Button(CloseView)
                {   name = "fullscreenCloseButton",
                    style =
                    {
                        position = Position.Absolute,
                        top = 0,
                        right = 0,
                    }
                };
                fullscreenCloseButton.AddToClassList("fullscreen-close-button");
                fullscreenCloseButton.AddToClassList("button");
                fullscreenContainer.Add(fullscreenCloseButton);

                Button switchObjectButton = new Button();
                switchObjectButton.AddToClassList("button");
                switchObjectButton.AddToClassList("title");
                switchObjectButton.AddToClassList("cutout-viewer-button");
                switchObjectButton.AddToClassList("cutout-switch-object-button");
                switchObjectButton.SetBinding("text", switchObjectButtonLocalized);
                switchObjectButton.RegisterCallback<ClickEvent>(_ =>
                {
                    OnSwitchObjectClicked();
                });
                fullscreenContainer.Add(switchObjectButton);
                
                UIDocument uiDocument = Object.FindFirstObjectByType<UIDocument>();
                if (uiDocument == null)
                {
                    Debug.LogError("CutoutViewer: No UIDocument found in scene");
                }

                uiDocument.rootVisualElement.Add(fullscreenContainer);
                fullscreenContainer.Focus();
                
                fullscreenContainer.RegisterCallback<KeyDownEvent>(OnFullscreenKeyDown);
            }
            else
            {
                Image fullscreenImage = fullscreenContainer.Q<Image>("fullscreenImage");
                fullscreenImage.image = texture;
                fullscreenImage.scaleMode = ScaleMode.ScaleToFit;
                fullscreenImage.style.width = Length.Percent(100);
                fullscreenImage.style.height = Length.Percent(100);
                fullscreenContainer.style.display = DisplayStyle.Flex;
                fullscreenContainer.Focus();
            }
        }
        
        private void OnSwitchObjectClicked()
        {
            if (_sceneController == null) return;

            _showingDonut = !_showingDonut;
            
            SetInteractionActive(_donutTarget, _showingDonut);
            SetInteractionActive(_cutoutTarget, !_showingDonut);

            Transform nextTarget = _showingDonut ? _donutTarget : _cutoutTarget;

            if (_rayMarchHelper != null)
            {
                if (_showingDonut) _rayMarchHelper.RenderOnlyObject1();
                else               _rayMarchHelper.RenderOnlyObject2();
            }

            if (nextTarget == null)
            {
                Debug.LogWarning("SwitchObject: target is null");
                return;
            }

            _sceneController.SetTarget(nextTarget, resetOrbit: true);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.button == 0) 
            {
                _isDragging = true;
                _fullscreenImage.CapturePointer(evt.pointerId);
                evt.StopPropagation();
            }
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (_isDragging && _sceneController != null)
            {
                _sceneController.OrbitCamera(evt.deltaPosition);
            }
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (_isDragging && evt.button == 0)
            {
                _isDragging = false;
                _fullscreenImage.ReleasePointer(evt.pointerId);
                evt.StopPropagation();
            }
        }

        private void OnWheel(WheelEvent evt)
        {
            if (_sceneController != null)
            {
                _sceneController.ZoomCamera(evt.delta.y);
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
            if (_sceneController != null)
            {
                _sceneController.SetViewActive(false);
            }
            if (_rayMarchHelper != null)
            {
                _rayMarchHelper.RenderBoth();
            }
            if (_columnRenderer != null)
                    _columnRenderer.enabled = false;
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
            switchObjectButtonLocalized = new LocalizedString
            {
                TableReference = ProjectConstants.StringTableOperation,
                TableEntryReference = "Viewer.SwitchCutout.Label"
            };
        }
        
        private void SetInteractionActive(Transform target, bool active)
        {
            if (target == null) return;

            Collider[] colliders = target.GetComponentsInChildren<Collider>(true);

            foreach (Collider col in colliders)
            {
                col.enabled = active;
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
