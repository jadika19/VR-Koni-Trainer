using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace VR_Koni.Examples.UIToolkit
{
    /// <summary>
    /// Recursively mirrors a UI Toolkit tree into Unity's accessibility hierarchy.
    ///
    /// This sample intentionally maps every visible VisualElement it finds. That makes it
    /// easy to inspect the whole tree in Accessibility Insights for Windows, and it also
    /// gives you a template for filtering out decorative elements later if you want a smaller
    /// accessibility surface.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class UIToolkitAccessibilityBridge : MonoBehaviour
    {
        private UIDocument uiDocument;
        private VisualElement rootElement;

        private AccessibilityHierarchy hierarchy;
        private readonly Dictionary<VisualElement, AccessibilityNode> nodeByElement = new();
        private readonly Dictionary<AccessibilityNode, Func<bool>> invokedHandlers = new();

        private bool hierarchyDirty = true;
        private bool lastScreenReaderEnabled;
        private Rect lastRefreshBounds;

        private void OnEnable()
        {
            uiDocument = GetComponent<UIDocument>();

            hierarchy = new AccessibilityHierarchy();
            AssistiveSupport.activeHierarchy = hierarchy;
            lastScreenReaderEnabled = AssistiveSupport.isScreenReaderEnabled;
            AssistiveSupport.screenReaderStatusChanged += HandleScreenReaderStatusChanged;

            RequestRebuild();
        }

        private void LateUpdate()
        {
            if (hierarchy == null || uiDocument == null)
                return;

            SyncActiveHierarchyIfNeeded();
            EnsureHierarchy();
            if (hierarchy == null || nodeByElement.Count == 0)
                return;

            SyncNodeProperties();
            hierarchy.RefreshNodeFrames();
            NotifyIfBoundsChanged();
        }

        private void OnDisable()
        {
            AssistiveSupport.screenReaderStatusChanged -= HandleScreenReaderStatusChanged;
            AssistiveSupport.activeHierarchy = null;

            ClearHierarchy();

            if (hierarchy != null)
            {
                hierarchy.Clear();
                hierarchy = null;
            }

            rootElement = null;
            lastRefreshBounds = Rect.zero;
        }

        private void HandleScreenReaderStatusChanged(bool enabled)
        {
            lastScreenReaderEnabled = enabled;
            if (enabled && hierarchy != null)
                AssistiveSupport.activeHierarchy = hierarchy;
        }

        private void SyncActiveHierarchyIfNeeded()
        {
            bool enabled = AssistiveSupport.isScreenReaderEnabled;
            if (enabled == lastScreenReaderEnabled)
                return;

            lastScreenReaderEnabled = enabled;
            if (enabled && hierarchy != null)
                AssistiveSupport.activeHierarchy = hierarchy;
        }

        private void EnsureHierarchy()
        {
            VisualElement currentRoot = uiDocument.rootVisualElement;
            if (currentRoot == null || currentRoot.panel == null)
                return;

            if (!ReferenceEquals(currentRoot, rootElement))
                hierarchyDirty = true;

            if (!hierarchyDirty)
                return;

            RebuildHierarchy(currentRoot);
        }

        /// <summary>
        /// Rebuilds the full accessibility tree from the current UI Toolkit tree.
        /// Call this again if your custom UXML adds/removes elements at runtime.
        /// </summary>
        public void RebuildHierarchy()
        {
            RebuildHierarchy(uiDocument != null ? uiDocument.rootVisualElement : null);
        }

        private void RebuildHierarchy(VisualElement currentRoot)
        {
            if (hierarchy == null)
                return;

            ClearHierarchy();
            rootElement = currentRoot;
            hierarchyDirty = false;
            lastRefreshBounds = Rect.zero;

            if (rootElement == null || rootElement.panel == null)
                return;

            AccessibilityNode firstNode = null;
            foreach (VisualElement child in rootElement.Children())
                firstNode = BuildNodeTree(child, null, firstNode);

            if (firstNode != null)
                AssistiveSupport.notificationDispatcher?.SendScreenChanged(firstNode);
        }

        private void ClearHierarchy()
        {
            foreach (KeyValuePair<AccessibilityNode, Func<bool>> entry in invokedHandlers)
                entry.Key.invoked -= entry.Value;

            invokedHandlers.Clear();
            nodeByElement.Clear();

            if (hierarchy != null)
                hierarchy.Clear();
        }

        private AccessibilityNode BuildNodeTree(VisualElement element, AccessibilityNode parent, AccessibilityNode firstNode)
        {
            if (element == null)
                return firstNode;

            AccessibilityNode node = hierarchy.AddNode(GetAccessibleLabel(element), parent);
            node.role = ResolveRole(element);
            node.hint = GetAccessibleHint(element);
            node.isActive = IsElementActive(element);
            node.frameGetter = () => GetScreenRect(element);
            node.value = GetAccessibleValue(element);

            nodeByElement[element] = node;
            if (firstNode == null)
                firstNode = node;

            if (element is Button button)
            {
                Func<bool> invokeHandler = () => ActivateButton(button);
                node.invoked += invokeHandler;
                invokedHandlers[node] = invokeHandler;
            }

            foreach (VisualElement child in element.Children())
                firstNode = BuildNodeTree(child, node, firstNode);

            return firstNode;
        }

        private void SyncNodeProperties()
        {
            foreach (KeyValuePair<VisualElement, AccessibilityNode> entry in nodeByElement)
            {
                VisualElement element = entry.Key;
                AccessibilityNode node = entry.Value;

                node.label = GetAccessibleLabel(element);
                node.role = ResolveRole(element);
                node.hint = GetAccessibleHint(element);
                node.value = GetAccessibleValue(element);
                node.isActive = IsElementActive(element);
            }
        }

        private void NotifyIfBoundsChanged()
        {
            Rect bounds = GetHierarchyBounds();
            if (ApproximatelyEqual(bounds, lastRefreshBounds))
                return;

            lastRefreshBounds = bounds;
            AssistiveSupport.notificationDispatcher?.SendLayoutChanged();
        }

        private Rect GetHierarchyBounds()
        {
            Rect combined = Rect.zero;
            bool hasBounds = false;

            foreach (VisualElement element in nodeByElement.Keys)
            {
                Rect bounds = GetScreenRect(element);
                if (bounds.width <= 0f || bounds.height <= 0f)
                    continue;

                if (!hasBounds)
                {
                    combined = bounds;
                    hasBounds = true;
                    continue;
                }

                combined = Union(combined, bounds);
            }

            return hasBounds ? combined : Rect.zero;
        }

        /// <summary>
        /// UI Toolkit gives us the element bounds in panel coordinates. For a typical
        /// ScreenSpaceOverlay UIDocument, those coordinates line up with desktop pixels,
        /// which is what Windows UI Automation expects for AccessibilityNode.frame.
        /// If you use a world-space panel, replace this with your camera/panel projection
        /// logic so the returned rectangle is still in screen coordinates.
        /// </summary>
        private Rect GetScreenRect(VisualElement element)
        {
            if (element == null || element.panel == null || !element.visible)
                return Rect.zero;

            Rect bounds = element.worldBound;
            if (bounds.width > 0f && bounds.height > 0f)
                return bounds;

            bool hasChildBounds = false;
            Rect combined = Rect.zero;
            foreach (VisualElement child in element.Children())
            {
                Rect childBounds = GetScreenRect(child);
                if (childBounds.width <= 0f || childBounds.height <= 0f)
                    continue;

                if (!hasChildBounds)
                {
                    combined = childBounds;
                    hasChildBounds = true;
                    continue;
                }

                combined = Union(combined, childBounds);
            }

            return hasChildBounds ? combined : Rect.zero;
        }

        private static Rect Union(Rect a, Rect b)
        {
            float minX = Mathf.Min(a.xMin, b.xMin);
            float minY = Mathf.Min(a.yMin, b.yMin);
            float maxX = Mathf.Max(a.xMax, b.xMax);
            float maxY = Mathf.Max(a.yMax, b.yMax);
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        private static bool ApproximatelyEqual(Rect a, Rect b)
        {
            const float epsilon = 0.5f;
            return Mathf.Abs(a.x - b.x) < epsilon
                && Mathf.Abs(a.y - b.y) < epsilon
                && Mathf.Abs(a.width - b.width) < epsilon
                && Mathf.Abs(a.height - b.height) < epsilon;
        }

        private bool ActivateButton(Button button)
        {
            if (button == null || !button.enabledInHierarchy)
                return false;

            using (ClickEvent clickEvent = ClickEvent.GetPooled())
            {
                clickEvent.target = button;
                button.SendEvent(clickEvent);
            }

            return true;
        }

        private static AccessibilityRole ResolveRole(VisualElement element)
        {
            if (element is Button)
                return AccessibilityRole.Button;

            if (element is Label)
                return AccessibilityRole.StaticText;

            if (element is Toggle)
                return AccessibilityRole.Toggle;

            if (element is Slider)
                return AccessibilityRole.Slider;

            if (element is TextField)
                return AccessibilityRole.TextField;

            if (element is ScrollView)
                return AccessibilityRole.ScrollView;

            if (element is Image)
                return AccessibilityRole.Image;

            return AccessibilityRole.Container;
        }

        private static bool IsElementActive(VisualElement element)
        {
            return element != null && element.visible;
        }

        private static string GetAccessibleHint(VisualElement element)
        {
            if (element is Button)
                return "Activate";

            if (element is Toggle)
                return "Toggle on or off";

            if (element is TextField)
                return "Editable text field";

            if (element is Slider)
                return "Adjust the slider value";

            if (element is ScrollView)
                return "Scrollable container";

            return string.Empty;
        }

        private static string GetAccessibleLabel(VisualElement element)
        {
            if (element == null)
                return string.Empty;

            string label = TryReadStringProperty(element, "label");
            if (!string.IsNullOrWhiteSpace(label))
                return label;

            if (element is Label uiLabel && !string.IsNullOrWhiteSpace(uiLabel.text))
                return uiLabel.text;

            if (element is Button button && !string.IsNullOrWhiteSpace(button.text))
                return button.text;

            string text = TryReadStringProperty(element, "text");
            if (!string.IsNullOrWhiteSpace(text))
                return text;

            if (!string.IsNullOrWhiteSpace(element.name))
                return element.name;

            return element.GetType().Name;
        }

        private static string GetAccessibleValue(VisualElement element)
        {
            if (element == null)
                return string.Empty;

            if (element is Toggle toggle)
                return toggle.value ? "On" : "Off";

            if (element is Slider slider)
                return slider.value.ToString("0.##");

            string value = TryReadValueAsString(element);
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value;
        }

        private static string TryReadStringProperty(object target, string propertyName)
        {
            PropertyInfo property = target.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
            if (property == null || property.PropertyType != typeof(string))
                return string.Empty;

            return property.GetValue(target) as string ?? string.Empty;
        }

        private static string TryReadValueAsString(object target)
        {
            PropertyInfo property = target.GetType().GetProperty("value", BindingFlags.Instance | BindingFlags.Public);
            if (property == null)
                return string.Empty;

            object rawValue = property.GetValue(target);
            return rawValue != null ? rawValue.ToString() : string.Empty;
        }

        public void RequestRebuild()
        {
            hierarchyDirty = true;
        }
    }
}
