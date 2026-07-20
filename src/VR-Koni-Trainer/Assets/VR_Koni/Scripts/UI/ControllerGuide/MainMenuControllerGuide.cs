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
            ResolveContainer();
            base.Start();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            RegisterGeometryCallback();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            container?.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        }

        private void ResolveContainer()
        {
            if (container != null)
            {
                return;
            }

            if (uiDocument == null)
            {
                uiDocument = GetComponent<UIDocument>();
            }

            if (uiDocument != null && uiDocument.rootVisualElement != null)
            {
                container = uiDocument.rootVisualElement.Q<VisualElement>(containerName);
            }

            RegisterGeometryCallback();
        }

        private void RegisterGeometryCallback()
        {
            if (container == null)
            {
                return;
            }

            container.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            container.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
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
            ResolveContainer();
            if (container == null)
            {
                return;
            }

            ControllerLayoutData layout = GetCurrentLayout();
            if (layout == null)
            {
                return;
            }

            container.style.backgroundImage = new StyleBackground(layout.CleanTexture);
            container.style.backgroundSize = new StyleBackgroundSize(new BackgroundSize(BackgroundSizeType.Contain));
            container.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
            container.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
            container.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);

            // Apply responsive width and aspect ratio based on the clean texture
            if (layout.CleanTexture != null)
            {
                float texAspect = (float)layout.CleanTexture.width / layout.CleanTexture.height;
                container.style.aspectRatio = texAspect;
                container.style.width = Length.Percent(100);
                container.style.height = StyleKeyword.Auto;
            }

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
            if (labelsOverlay == null)
            {
                return;
            }

            labelsOverlay.Clear();

            float containerWidth = container.resolvedStyle.width;
            float containerHeight = container.resolvedStyle.height;

            if (containerWidth <= 0 || containerHeight <= 0 || layout.CleanTexture == null)
            {
                return;
            }

            // Calculate actual drawn texture rectangle inside the container (contain behavior)
            float texAspect = (float)layout.CleanTexture.width / layout.CleanTexture.height;
            float containerAspect = containerWidth / containerHeight;

            float drawnWidth;
            float drawnHeight;
            float leftOffset;
            float bottomOffset;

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

            DrawLeaderLines(layout, drawnWidth, drawnHeight, leftOffset, bottomOffset, containerHeight);
            DrawButtonLabels(layout, drawnWidth, drawnHeight, leftOffset, bottomOffset, containerHeight);
        }

        private void DrawLeaderLines(
            ControllerLayoutData layout,
            float drawnWidth,
            float drawnHeight,
            float leftOffset,
            float bottomOffset,
            float containerHeight)
        {
            for (int i = 0; i < layout.LeaderLines.Count; i++)
            {
                ControllerLayoutData.LeaderLine line = layout.LeaderLines[i];
                float startX = leftOffset + line.StartPosition.x * drawnWidth;
                float startY = bottomOffset + line.StartPosition.y * drawnHeight;
                float thickness = line.Thickness <= 0f ? 2f : line.Thickness;
                float pixelLength = line.Length * drawnWidth;

                VisualElement lineEl = new VisualElement();
                lineEl.name = string.IsNullOrEmpty(line.Name) ? $"LeaderLine_{i + 1}" : $"LeaderLine_{line.Name}";
                lineEl.style.position = Position.Absolute;
                lineEl.style.left = startX;
                lineEl.style.top = containerHeight - startY - thickness / 2f; // Convert Y to top-origin
                lineEl.style.width = pixelLength;
                lineEl.style.height = thickness;
                lineEl.style.backgroundColor = Color.black;
                lineEl.style.transformOrigin = new StyleTransformOrigin(new TransformOrigin(Length.Percent(0), Length.Percent(50)));
                lineEl.style.rotate = new StyleRotate(new Rotate(Angle.Degrees(-line.Rotation)));
                lineEl.pickingMode = PickingMode.Ignore;
                labelsOverlay.Add(lineEl);
            }
        }

        private void DrawButtonLabels(
            ControllerLayoutData layout,
            float drawnWidth,
            float drawnHeight,
            float leftOffset,
            float bottomOffset,
            float containerHeight)
        {
            foreach (KeyValuePair<ControllerButton, List<string>> buttonActions in CollectActionsByButton(layout))
            {
                if (!layout.TryGetAnchor(buttonActions.Key, out ControllerLayoutData.ButtonAnchor anchor))
                {
                    continue;
                }

                float labelX = leftOffset + anchor.NormalizedPosition.x * drawnWidth;
                float labelY = bottomOffset + anchor.NormalizedPosition.y * drawnHeight;

                string buttonDisplayName = GetButtonDisplayName(buttonActions.Key);
                string actionsText = string.Join("\n", buttonActions.Value.ConvertAll(action => $"• <b>{action}</b>"));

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
