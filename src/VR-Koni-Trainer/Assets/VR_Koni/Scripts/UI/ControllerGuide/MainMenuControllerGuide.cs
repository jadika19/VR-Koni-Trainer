using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace VR_Koni.UI.ControllerGuide
{
    public class MainMenuControllerGuide : ControllerGuideBase
    {
        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private string containerName = "GuideImageContainer";
        
        private VisualElement container;
        private VisualElement labelsOverlay;
        private float lastWidth;
        private float lastHeight;

        protected override void Start()
        {
            if (uiDocument == null)
                uiDocument = GetComponent<UIDocument>();
            
            if (uiDocument != null && uiDocument.rootVisualElement != null)
            {
                container = uiDocument.rootVisualElement.Q<VisualElement>(containerName);
            }
            
            if (container != null)
            {
                container.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
                container.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            }
            
            base.Start();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (container != null)
            {
                container.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
                container.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (container != null)
            {
                container.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            }
        }

        private void OnGeometryChanged(GeometryChangedEvent evt)
        {
            // Recreate labels if size changed significantly
            if (Mathf.Abs(evt.newRect.width - lastWidth) > 0.1f || Mathf.Abs(evt.newRect.height - lastHeight) > 0.1f)
            {
                lastWidth = evt.newRect.width;
                lastHeight = evt.newRect.height;
                UpdateGuide();
            }
        }

        protected override void UpdateGuide()
        {
            if (container == null)
            {
                if (uiDocument == null)
                    uiDocument = GetComponent<UIDocument>();
                
                if (uiDocument != null && uiDocument.rootVisualElement != null)
                {
                    container = uiDocument.rootVisualElement.Q<VisualElement>(containerName);
                    if (container != null)
                    {
                        container.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
                        container.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
                    }
                }
            }

            if (container == null) return;

            var layout = GetCurrentLayout();
            if (layout == null) return;

            // Set background texture
            container.style.backgroundImage = new StyleBackground(layout.cleanTexture);
            container.style.backgroundSize = new StyleBackgroundSize(new BackgroundSize(BackgroundSizeType.Contain));
            container.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
            container.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
            container.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);

            // Apply responsive width and aspect ratio based on cleanTexture
            if (layout.cleanTexture != null)
            {
                float texWidth = layout.cleanTexture.width;
                float texHeight = layout.cleanTexture.height;
                float texAspect = texWidth / texHeight;
                container.style.aspectRatio = texAspect;
                container.style.width = Length.Percent(100);
                container.style.height = StyleKeyword.Auto;
            }

            // Ensure overlay exists
            if (labelsOverlay == null)
            {
                labelsOverlay = new VisualElement();
                labelsOverlay.name = "LabelsOverlay";
                labelsOverlay.style.position = Position.Absolute;
                labelsOverlay.style.left = 0;
                labelsOverlay.style.top = 0;
                labelsOverlay.style.width = Length.Percent(100);
                labelsOverlay.style.height = Length.Percent(100);
                labelsOverlay.pickingMode = PickingMode.Ignore;
                container.Add(labelsOverlay);
            }

            CreateLabels(layout);
        }

        private void CreateLabels(ControllerLayoutData layout)
        {
            if (labelsOverlay == null) return;
            labelsOverlay.Clear();

            float containerWidth = container.resolvedStyle.width;
            float containerHeight = container.resolvedStyle.height;

            if (containerWidth <= 0 || containerHeight <= 0 || layout.cleanTexture == null) return;

            // Calculate actual drawn texture rectangle inside the container (contain behavior)
            float texWidth = layout.cleanTexture.width;
            float texHeight = layout.cleanTexture.height;
            float texAspect = texWidth / texHeight;
            float containerAspect = containerWidth / containerHeight;

            float drawnWidth, drawnHeight;
            float leftOffset, bottomOffset;

            if (containerAspect > texAspect)
            {
                // Container is wider than texture: height is matched, width is scaled
                drawnHeight = containerHeight;
                drawnWidth = drawnHeight * texAspect;
                leftOffset = (containerWidth - drawnWidth) / 2f;
                bottomOffset = 0f;
            }
            else
            {
                // Container is taller than texture: width is matched, height is scaled
                drawnWidth = containerWidth;
                drawnHeight = drawnWidth / texAspect;
                leftOffset = 0f;
                bottomOffset = (containerHeight - drawnHeight) / 2f;
            }

            // 1. Draw all configured leader lines
            Debug.Log($"[ControllerGuide] Drawing {layout.leaderLines.Count} leader lines for {layout.name}. Container size: {containerWidth:F1}x{containerHeight:F1}");
            for (int i = 0; i < layout.leaderLines.Count; i++)
            {
                var line = layout.leaderLines[i];
                float startX = leftOffset + line.startPosition.x * drawnWidth;
                float startY = bottomOffset + line.startPosition.y * drawnHeight;
                float thickness = line.thickness <= 0f ? 2f : line.thickness;
                float pixelLength = line.length * drawnWidth;

                VisualElement lineEl = new VisualElement();
                lineEl.name = string.IsNullOrEmpty(line.name) ? $"LeaderLine_{i + 1}" : $"LeaderLine_{line.name}";
                lineEl.style.position = Position.Absolute;
                lineEl.style.left = startX;
                lineEl.style.top = containerHeight - startY - thickness / 2f; // Convert Y to top-origin
                lineEl.style.width = pixelLength;
                lineEl.style.height = thickness;
                lineEl.style.backgroundColor = Color.black;
                lineEl.style.transformOrigin = new StyleTransformOrigin(new TransformOrigin(Length.Percent(0), Length.Percent(50)));
                lineEl.style.rotate = new StyleRotate(new Rotate(Angle.Degrees(-line.rotation)));
                lineEl.pickingMode = PickingMode.Ignore;
                labelsOverlay.Add(lineEl);

                Debug.Log($"[ControllerGuide] Drew line {i + 1} ('{line.name}'): Start = ({startX:F1}, {startY:F1}) -> top = {lineEl.style.top.value.value:F1}, Length = {pixelLength:F1}, Rot = {line.rotation:F1}");
            }

            // 2. Draw all active labels at their direct anchor positions
            var mappings = GetMappings();
            Debug.Log($"[ControllerGuide] Found {mappings.Count} mapping entries in mappingData.");

            // Group actions by their target physical button to prevent overlaps
            Dictionary<ControllerButton, List<string>> buttonActions = new Dictionary<ControllerButton, List<string>>();

            foreach (var mapping in mappings)
            {
                if (mapping.actionReference == null)
                {
                    Debug.Log("[ControllerGuide] Mapping has null actionReference. Skipping.");
                    continue;
                }

                var action = mapping.actionReference.action;
                var buttons = GetButtonsForAction(action);
                Debug.Log($"[ControllerGuide] Action '{action?.name}' mapped to {buttons.Count} buttons.");
                
                foreach (var buttonType in buttons)
                {
                    int anchorIndex = layout.anchors.FindIndex(a => a.button == buttonType);
                    if (anchorIndex < 0)
                    {
                        Debug.Log($"[ControllerGuide] No anchor found for button '{buttonType}' in layout '{layout.name}'. Skipping.");
                        continue;
                    }

                    string actionName = mapping.label.GetLocalizedString();
                    if (string.IsNullOrEmpty(actionName)) continue;

                    if (!buttonActions.ContainsKey(buttonType))
                    {
                        buttonActions[buttonType] = new List<string>();
                    }
                    
                    if (!buttonActions[buttonType].Contains(actionName))
                    {
                        buttonActions[buttonType].Add(actionName);
                    }
                }
            }

            // Render grouped labels
            foreach (var kvp in buttonActions)
            {
                ControllerButton buttonType = kvp.Key;
                List<string> actions = kvp.Value;

                int anchorIndex = layout.anchors.FindIndex(a => a.button == buttonType);
                var anchor = layout.anchors[anchorIndex];

                float labelX = leftOffset + anchor.normalizedPosition.x * drawnWidth;
                float labelY = bottomOffset + anchor.normalizedPosition.y * drawnHeight;

                string buttonDisplayName = GetButtonDisplayName(buttonType);

                // Stack all action names vertically as bullet points
                string actionsText = "";
                for (int i = 0; i < actions.Count; i++)
                {
                    actionsText += $"• <b>{actions[i]}</b>";
                    if (i < actions.Count - 1)
                    {
                        actionsText += "\n";
                    }
                }

                Debug.Log($"[ControllerGuide] Drawing label for button '{buttonType}': Actions count = {actions.Count} at pos ({labelX:F1}, {labelY:F1})");

                Label label = new Label();
                label.text = $"{actionsText}\n({buttonDisplayName})";
                label.style.position = Position.Absolute;
                label.style.left = labelX;
                label.style.top = containerHeight - labelY; // Convert Y to top-origin
                label.style.unityTextAlign = TextAnchor.MiddleCenter;
                label.style.fontSize = labelFontSize;

                // Explicitly set text color to black to be visible on light controller backgrounds
                label.style.color = Color.black;

                // Center the label on the target coordinate
                label.style.translate = new StyleTranslate(new Translate(Length.Percent(-50), Length.Percent(-50)));

                label.AddToClassList("controller-guide-label");
                labelsOverlay.Add(label);
            }
        }
    }
}
