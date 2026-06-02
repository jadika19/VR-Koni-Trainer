using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace VR_Koni.UI.Accessibility
{
    /// <summary>
    /// Owns an accessibility hierarchy for a single screen and keeps node data in sync with UI Toolkit elements.
    /// </summary>
    public sealed class ScreenReaderHierarchyController : IDisposable
    {
        private sealed class Binding
        {
            public VisualElement Element;
            public AccessibilityNode Node;
            public Func<string> LabelProvider;
            public Func<AccessibilityState> StateProvider;
            public Func<bool> IsActiveProvider;
            public Func<bool> InvokedHandler;
            public EventCallback<GeometryChangedEvent> GeometryChangedHandler;
        }

        private readonly AccessibilityHierarchy hierarchy = new();
        private readonly List<Binding> bindings = new();
        private bool disposed;

        public ScreenReaderHierarchyController()
        {
            AssistiveSupport.screenReaderStatusChanged += OnScreenReaderStatusChanged;
            ActivateIfScreenReaderEnabled();
        }

        public AccessibilityNode RegisterElement(
            VisualElement element,
            AccessibilityRole role,
            Func<bool> onInvoked = null,
            Func<string> labelProvider = null,
            Func<AccessibilityState> stateProvider = null,
            Func<bool> isActiveProvider = null,
            string hint = null)
        {
            if (disposed || element == null)
                return null;

            AccessibilityNode node = hierarchy.AddNode();
            node.role = role;

            if (!string.IsNullOrWhiteSpace(hint))
                node.hint = hint;

            Binding binding = new Binding
            {
                Element = element,
                Node = node,
                LabelProvider = labelProvider,
                StateProvider = stateProvider,
                IsActiveProvider = isActiveProvider,
                InvokedHandler = onInvoked
            };

            if (binding.InvokedHandler != null)
                binding.Node.invoked += binding.InvokedHandler;

            binding.GeometryChangedHandler = _ => UpdateBinding(binding);
            element.RegisterCallback(binding.GeometryChangedHandler);

            bindings.Add(binding);
            UpdateBinding(binding);
            ActivateIfScreenReaderEnabled();
            return node;
        }

        public void Refresh()
        {
            if (disposed)
                return;

            foreach (Binding binding in bindings)
            {
                UpdateBinding(binding);
            }

            ActivateIfScreenReaderEnabled();
        }

        public void Dispose()
        {
            if (disposed)
                return;

            disposed = true;
            AssistiveSupport.screenReaderStatusChanged -= OnScreenReaderStatusChanged;

            foreach (Binding binding in bindings)
            {
                if (binding.Element != null && binding.GeometryChangedHandler != null)
                    binding.Element.UnregisterCallback(binding.GeometryChangedHandler);

                if (binding.Node != null && binding.InvokedHandler != null)
                    binding.Node.invoked -= binding.InvokedHandler;
            }

            bindings.Clear();

            if (ReferenceEquals(AssistiveSupport.activeHierarchy, hierarchy))
                AssistiveSupport.activeHierarchy = null;
        }

        private void OnScreenReaderStatusChanged(bool enabled)
        {
            if (disposed)
                return;

            if (ShouldActivateHierarchy(enabled))
            {
                AssistiveSupport.activeHierarchy = hierarchy;
                Refresh();
            }
        }

        private void ActivateIfScreenReaderEnabled()
        {
            if (!disposed && ShouldActivateHierarchy(AssistiveSupport.isScreenReaderEnabled))
                AssistiveSupport.activeHierarchy = hierarchy;
        }

        private static bool ShouldActivateHierarchy(bool isScreenReaderEnabled)
        {
#if UNITY_EDITOR
            _ = isScreenReaderEnabled;
            // In-editor status detection can be inconsistent on some platforms.
            // Keep hierarchy active so the Accessibility Hierarchy Viewer can inspect it.
            return true;
#else
            return isScreenReaderEnabled;
#endif
        }

        private static void UpdateBinding(Binding binding)
        {
            if (binding?.Node == null)
                return;

            string label = binding.LabelProvider?.Invoke();
            if (string.IsNullOrWhiteSpace(label))
                label = InferLabel(binding.Element);
            binding.Node.label = label;

            binding.Node.state = binding.StateProvider?.Invoke() ?? InferState(binding.Element);
            binding.Node.isActive = binding.IsActiveProvider?.Invoke() ?? IsVisibleInHierarchy(binding.Element);
            binding.Node.frame = ToScreenRect(binding.Element);
        }

        private static AccessibilityState InferState(VisualElement element)
        {
            return element != null && !element.enabledSelf
                ? AccessibilityState.Disabled
                : AccessibilityState.None;
        }

        private static string InferLabel(VisualElement element)
        {
            if (element == null)
                return string.Empty;

            return element switch
            {
                Button button when !string.IsNullOrWhiteSpace(button.text) => button.text,
                Label label when !string.IsNullOrWhiteSpace(label.text) => label.text,
                TextField textField when !string.IsNullOrWhiteSpace(textField.label) => textField.label,
                Toggle toggle when !string.IsNullOrWhiteSpace(toggle.label) => toggle.label,
                _ => element.name
            };
        }

        private static bool IsVisibleInHierarchy(VisualElement element)
        {
            if (element == null || element.panel == null)
                return false;

            for (VisualElement current = element; current != null; current = current.parent)
            {
                if (current.resolvedStyle.display == DisplayStyle.None)
                    return false;

                if (current.resolvedStyle.visibility == Visibility.Hidden)
                    return false;
            }

            return true;
        }

        private static Rect ToScreenRect(VisualElement element)
        {
            if (element?.panel == null)
                return default;

            Rect worldRect = element.worldBound;
            float scale = element.panel.scaledPixelsPerPoint;
            return new Rect(worldRect.position * scale, worldRect.size * scale);
        }

        public static bool InvokeAsSubmit(VisualElement element)
        {
            if (element == null)
                return false;

            using NavigationSubmitEvent submitEvent = NavigationSubmitEvent.GetPooled();
            submitEvent.target = element;
            element.SendEvent(submitEvent);
            return true;
        }

        public static bool InvokeAsClick(VisualElement element)
        {
            if (element == null)
                return false;

            using ClickEvent clickEvent = ClickEvent.GetPooled();
            clickEvent.target = element;
            element.SendEvent(clickEvent);
            return true;
        }
    }
}




