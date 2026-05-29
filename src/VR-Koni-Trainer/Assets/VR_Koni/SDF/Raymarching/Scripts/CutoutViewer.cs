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
        private static readonly Color CutoutButtonBackgroundColor = new(18f / 255f, 18f / 255f, 18f / 255f);
        private static readonly Color CutoutButtonTextColor = Color.white;
        private static readonly Color CutoutButtonBorderColor = new(0f, 122f / 255f, 1f);

        private VisualElement buttonContainer;
        private VisualElement fullscreenContainer;
        
        private Image _fullscreenImage; 
        private SimpleViewer _sceneController;
        private bool _isDragging;
        
        private Transform _cutoutTarget;
        private Transform _donutTarget;
        private bool _showingDonut;
        private Button _openViewerButton;
        private Button _switchObjectButton;
        private Button _cervixButton;
        private Button _biopsyButton;
        private bool _openViewerLocalizationCallbackRegistered;
        private bool _fullscreenLocalizationCallbacksRegistered;

        private LocalizedString openViewerButtonLocalized;
        private LocalizedString switchObjectButtonLocalized;
        
        private LocalizedString cervixButtonLocalized;
        private LocalizedString biopsyButtonLocalized;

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
            RegisterOpenViewerLocalizationCallback();
        }
        
        private void OnDetach(DetachFromPanelEvent evt)
        {
            UnregisterOpenViewerLocalizationCallback();
            UnregisterFullscreenLocalizationCallbacks();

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
            
                _openViewerButton = new Button();
                _openViewerButton.AddToClassList("button");
                _openViewerButton.AddToClassList("title");
                _openViewerButton.AddToClassList("cutout-viewer-button");
                _openViewerButton.text = openViewerButtonLocalized.GetLocalizedString();
                ApplyHighlightedButtonStyle(_openViewerButton);
                _openViewerButton.RegisterCallback<ClickEvent>(_ =>
                {
                    SetFullscreenImage(RenderTexture);
                });
                buttonContainer.Add(_openViewerButton);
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

                _switchObjectButton = new Button();
                _switchObjectButton.AddToClassList("button");
                _switchObjectButton.AddToClassList("title");
                _switchObjectButton.AddToClassList("cutout-viewer-button");
                _switchObjectButton.AddToClassList("cutout-switch-object-button");
                _switchObjectButton.text = switchObjectButtonLocalized.GetLocalizedString();
                _switchObjectButton.SetBinding("text", switchObjectButtonLocalized);

                _switchObjectButton.style.position = Position.Absolute;
                _switchObjectButton.style.right = 24;
                _switchObjectButton.style.bottom = 16;
                _switchObjectButton.RegisterCallback<ClickEvent>(_ =>

                {
                    OnSwitchObjectClicked();
                });
                fullscreenContainer.Add(_switchObjectButton);

                _cervixButton = new Button();
                _cervixButton.AddToClassList("button");
                _cervixButton.AddToClassList("title");
                _cervixButton.AddToClassList("cutout-viewer-button");
                _cervixButton.text = cervixButtonLocalized.GetLocalizedString();
                _cervixButton.style.position = Position.Absolute;
                _cervixButton.style.right = 24;
                _cervixButton.style.bottom = 88;
                _cervixButton.RegisterCallback<ClickEvent>(_ =>
                {
                    ShowCervixView();
                });
                fullscreenContainer.Add(_cervixButton);

                _biopsyButton = new Button();
                _biopsyButton.AddToClassList("button");
                _biopsyButton.AddToClassList("title");
                _biopsyButton.AddToClassList("cutout-viewer-button");
                _biopsyButton.text = biopsyButtonLocalized.GetLocalizedString();
                _biopsyButton.style.position = Position.Absolute;
                _biopsyButton.style.right = 24;
                _biopsyButton.style.bottom = 160;
                _biopsyButton.RegisterCallback<ClickEvent>(_ =>
                {
                    ShowBiopsyView();
                });
                fullscreenContainer.Add(_biopsyButton);
                
                UIDocument uiDocument = Object.FindFirstObjectByType<UIDocument>();
                if (uiDocument == null)
                {
                    Debug.LogError("CutoutViewer: No UIDocument found in scene");
                }

                uiDocument.rootVisualElement.Add(fullscreenContainer);
                RegisterFullscreenLocalizationCallbacks();
                UpdateActiveViewButtons();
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
                RegisterFullscreenLocalizationCallbacks();
                UpdateActiveViewButtons();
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
            UpdateActiveViewButtons();
        }

        private void ShowCervixView()
        {
            if (_sceneController == null) return;
            if (_donutTarget == null)
            {
                Debug.LogWarning("ShowCervixView: target is null");
                return;
            }

            _showingDonut = true;

            if (_rayMarchHelper != null)
                _rayMarchHelper.RenderOnlyObject1();

            _sceneController.SetTarget(_donutTarget, resetOrbit: true);
            UpdateActiveViewButtons();
        }

        private void ShowBiopsyView()
        {
            if (_sceneController == null) return;
            if (_cutoutTarget == null)
            {
                Debug.LogWarning("ShowBiopsyView: target is null");
                return;
            }

            _showingDonut = false;

            if (_rayMarchHelper != null)
                _rayMarchHelper.RenderOnlyObject2();

            _sceneController.SetTarget(_cutoutTarget, resetOrbit: true);
            UpdateActiveViewButtons();
        }

        private void UpdateActiveViewButtons()
        {
            if (_cervixButton == null || _biopsyButton == null) return;

            ApplyHighlightedButtonStyle(_cervixButton, _showingDonut);
            ApplyHighlightedButtonStyle(_biopsyButton, !_showingDonut);
        }

        private static void ApplyHighlightedButtonStyle(Button button, bool isHighlighted = true)
        {
            if (button == null) return;

            if (!isHighlighted)
            {
                button.style.backgroundColor = StyleKeyword.Null;
                button.style.color = StyleKeyword.Null;
                button.style.borderTopWidth = StyleKeyword.Null;
                button.style.borderRightWidth = StyleKeyword.Null;
                button.style.borderBottomWidth = StyleKeyword.Null;
                button.style.borderLeftWidth = StyleKeyword.Null;
                button.style.borderTopColor = StyleKeyword.Null;
                button.style.borderRightColor = StyleKeyword.Null;
                button.style.borderBottomColor = StyleKeyword.Null;
                button.style.borderLeftColor = StyleKeyword.Null;
                return;
            }

            button.style.backgroundColor = CutoutButtonBackgroundColor;
            button.style.color = CutoutButtonTextColor;
            button.style.borderTopWidth = 2;
            button.style.borderRightWidth = 2;
            button.style.borderBottomWidth = 2;
            button.style.borderLeftWidth = 2;
            button.style.borderTopColor = CutoutButtonBorderColor;
            button.style.borderRightColor = CutoutButtonBorderColor;
            button.style.borderBottomColor = CutoutButtonBorderColor;
            button.style.borderLeftColor = CutoutButtonBorderColor;
        }

        private void RegisterOpenViewerLocalizationCallback()
        {
            if (_openViewerLocalizationCallbackRegistered || _openViewerButton == null) return;

            openViewerButtonLocalized.StringChanged += OnOpenViewerButtonTextChanged;
            _openViewerLocalizationCallbackRegistered = true;
            openViewerButtonLocalized.RefreshString();
        }

        private void UnregisterOpenViewerLocalizationCallback()
        {
            if (!_openViewerLocalizationCallbackRegistered) return;

            openViewerButtonLocalized.StringChanged -= OnOpenViewerButtonTextChanged;
            _openViewerLocalizationCallbackRegistered = false;
        }

        private void RegisterFullscreenLocalizationCallbacks()
        {
            if (_fullscreenLocalizationCallbacksRegistered ||
                _switchObjectButton == null ||
                _cervixButton == null ||
                _biopsyButton == null)
            {
                return;
            }

            switchObjectButtonLocalized.StringChanged += OnSwitchObjectButtonTextChanged;
            cervixButtonLocalized.StringChanged += OnCervixButtonTextChanged;
            biopsyButtonLocalized.StringChanged += OnBiopsyButtonTextChanged;
            _fullscreenLocalizationCallbacksRegistered = true;

            switchObjectButtonLocalized.RefreshString();
            cervixButtonLocalized.RefreshString();
            biopsyButtonLocalized.RefreshString();
        }

        private void UnregisterFullscreenLocalizationCallbacks()
        {
            if (!_fullscreenLocalizationCallbacksRegistered) return;

            switchObjectButtonLocalized.StringChanged -= OnSwitchObjectButtonTextChanged;
            cervixButtonLocalized.StringChanged -= OnCervixButtonTextChanged;
            biopsyButtonLocalized.StringChanged -= OnBiopsyButtonTextChanged;
            _fullscreenLocalizationCallbacksRegistered = false;
        }

        private void OnSwitchObjectButtonTextChanged(string value)
        {
            if (_switchObjectButton != null)
                _switchObjectButton.text = value;
        }

        private void OnOpenViewerButtonTextChanged(string value)
        {
            if (_openViewerButton != null)
                _openViewerButton.text = value;
        }

        private void OnCervixButtonTextChanged(string value)
        {
            if (_cervixButton != null)
                _cervixButton.text = value;
        }

        private void OnBiopsyButtonTextChanged(string value)
        {
            if (_biopsyButton != null)
                _biopsyButton.text = value;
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
                _sceneController.OrbitCamera(new Vector3(
                    evt.deltaPosition.x,
                    -evt.deltaPosition.y,
                    evt.deltaPosition.z));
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
            cervixButtonLocalized = new LocalizedString
            {
                TableReference = ProjectConstants.StringTableOperation,
                TableEntryReference = "Viewer.Cervix.Label"
            };

            biopsyButtonLocalized = new LocalizedString
            {
                TableReference = ProjectConstants.StringTableOperation,
                TableEntryReference = "Viewer.Biopsy.Label"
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
