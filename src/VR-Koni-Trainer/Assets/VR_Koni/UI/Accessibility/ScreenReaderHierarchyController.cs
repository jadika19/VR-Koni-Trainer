using System;
using System.Collections.Generic;
using System.Reflection;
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
            public Func<string> ValueProvider;
            public Func<string> HintProvider;
            public Func<AccessibilityState> StateProvider;
            public Func<bool> IsActiveProvider;
            public Func<bool> InvokedHandler;
            public EventCallback<GeometryChangedEvent> GeometryChangedHandler;
            public EventCallback<ClickEvent> ClickHandler;
            public EventCallback<ChangeEvent<bool>> BoolChangedHandler;
            public EventCallback<ChangeEvent<float>> FloatChangedHandler;
            public EventCallback<ChangeEvent<string>> StringChangedHandler;
            public EventCallback<ChangeEvent<int>> IntChangedHandler;
        }

        private sealed class WatchedRoot
        {
            public VisualElement Root;
            public bool IncludeStaticText;
            public EventCallback<GeometryChangedEvent> GeometryChangedHandler;
        }

        private readonly AccessibilityHierarchy hierarchy = new();
        private readonly List<Binding> bindings = new();
        private readonly Dictionary<VisualElement, Binding> bindingByElement = new();
        private readonly List<WatchedRoot> watchedRoots = new();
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
            Func<string> valueProvider = null,
            Func<AccessibilityState> stateProvider = null,
            Func<bool> isActiveProvider = null,
            string hint = null,
            Func<string> hintProvider = null)
        {
            if (disposed || element == null)
                return null;

            if (bindingByElement.TryGetValue(element, out Binding existing))
            {
                existing.Node.role = role;
                existing.LabelProvider = labelProvider;
                existing.ValueProvider = valueProvider;
                existing.StateProvider = stateProvider;
                existing.IsActiveProvider = isActiveProvider;
                existing.HintProvider = hintProvider ?? (() => hint);
                UpdateBinding(existing);
                return existing.Node;
            }

            AccessibilityNode node = hierarchy.AddNode();
            node.role = role;
            node.frameGetter = () => ToScreenRect(element);

            if (!string.IsNullOrWhiteSpace(hint))
                node.hint = hint;

            Binding binding = new Binding
            {
                Element = element,
                Node = node,
                LabelProvider = labelProvider,
                ValueProvider = valueProvider,
                HintProvider = hintProvider ?? (() => hint),
                StateProvider = stateProvider,
                IsActiveProvider = isActiveProvider,
                InvokedHandler = onInvoked
            };

            if (binding.InvokedHandler != null)
                binding.Node.invoked += binding.InvokedHandler;

            binding.GeometryChangedHandler = _ => UpdateBinding(binding);
            element.RegisterCallback<GeometryChangedEvent>(binding.GeometryChangedHandler);
            binding.ClickHandler = _ => QueueRefresh(element);
            binding.BoolChangedHandler = _ => QueueRefresh(element);
            binding.FloatChangedHandler = _ => QueueRefresh(element);
            binding.StringChangedHandler = _ => QueueRefresh(element);
            binding.IntChangedHandler = _ => QueueRefresh(element);
            element.RegisterCallback<ClickEvent>(binding.ClickHandler);
            element.RegisterCallback<ChangeEvent<bool>>(binding.BoolChangedHandler);
            element.RegisterCallback<ChangeEvent<float>>(binding.FloatChangedHandler);
            element.RegisterCallback<ChangeEvent<string>>(binding.StringChangedHandler);
            element.RegisterCallback<ChangeEvent<int>>(binding.IntChangedHandler);

            bindings.Add(binding);
            bindingByElement[element] = binding;
            UpdateBinding(binding);
            ActivateIfScreenReaderEnabled();
            return node;
        }

        public void RegisterFocusableDescendants(VisualElement root, bool includeStaticText = false)
        {
            if (disposed || root == null)
                return;

            WatchRoot(root, includeStaticText);
            RegisterFocusableDescendantsNow(root, includeStaticText);
        }

        public void Refresh(bool notifyLayoutChanged = true)
        {
            if (disposed)
                return;

            RefreshWatchedRoots();

            foreach (Binding binding in bindings)
            {
                UpdateBinding(binding);
            }

            ActivateIfScreenReaderEnabled();

            if (notifyLayoutChanged && ReferenceEquals(AssistiveSupport.activeHierarchy, hierarchy))
                AssistiveSupport.notificationDispatcher?.SendLayoutChanged();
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
                    binding.Element.UnregisterCallback<GeometryChangedEvent>(binding.GeometryChangedHandler);

                if (binding.Element != null && binding.ClickHandler != null)
                    binding.Element.UnregisterCallback<ClickEvent>(binding.ClickHandler);

                if (binding.Element != null && binding.BoolChangedHandler != null)
                    binding.Element.UnregisterCallback<ChangeEvent<bool>>(binding.BoolChangedHandler);

                if (binding.Element != null && binding.FloatChangedHandler != null)
                    binding.Element.UnregisterCallback<ChangeEvent<float>>(binding.FloatChangedHandler);

                if (binding.Element != null && binding.StringChangedHandler != null)
                    binding.Element.UnregisterCallback<ChangeEvent<string>>(binding.StringChangedHandler);

                if (binding.Element != null && binding.IntChangedHandler != null)
                    binding.Element.UnregisterCallback<ChangeEvent<int>>(binding.IntChangedHandler);

                if (binding.Node != null && binding.InvokedHandler != null)
                    binding.Node.invoked -= binding.InvokedHandler;
            }

            foreach (WatchedRoot watchedRoot in watchedRoots)
            {
                if (watchedRoot.Root != null && watchedRoot.GeometryChangedHandler != null)
                    watchedRoot.Root.UnregisterCallback<GeometryChangedEvent>(watchedRoot.GeometryChangedHandler);
            }

            bindings.Clear();
            bindingByElement.Clear();
            watchedRoots.Clear();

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

        private void QueueRefresh(VisualElement element)
        {
            if (disposed || element == null)
                return;

            element.schedule.Execute(() => Refresh()).ExecuteLater(0);
        }

        private static void UpdateBinding(Binding binding)
        {
            if (binding?.Node == null)
                return;

            string label = binding.LabelProvider?.Invoke();
            if (string.IsNullOrWhiteSpace(label))
                label = InferLabel(binding.Element);
            binding.Node.label = label;

            string hint = binding.HintProvider?.Invoke();
            if (string.IsNullOrWhiteSpace(hint))
                hint = InferHint(binding.Element);
            binding.Node.hint = hint;

            binding.Node.value = binding.ValueProvider?.Invoke() ?? InferValue(binding.Element);
            binding.Node.state = binding.StateProvider?.Invoke() ?? InferState(binding.Element);
            binding.Node.isActive = binding.IsActiveProvider?.Invoke() ?? IsVisibleInHierarchy(binding.Element);
            binding.Node.frame = ToScreenRect(binding.Element);
        }

        private static AccessibilityState InferState(VisualElement element)
        {
            if (element == null || !element.enabledInHierarchy)
                return AccessibilityState.Disabled;

            if (element is Toggle toggle && toggle.value)
                return AccessibilityState.Selected;

            return element.ClassListContains("selected")
                ? AccessibilityState.Selected
                : AccessibilityState.None;
        }

        private static string InferLabel(VisualElement element)
        {
            if (element == null)
                return string.Empty;

            string accessibilityLabel = TryReadStringProperty(element, "accessibilityLabel");
            if (!string.IsNullOrWhiteSpace(accessibilityLabel))
                return accessibilityLabel;

            return element switch
            {
                Button button when !string.IsNullOrWhiteSpace(button.text) => button.text,
                Label label when !string.IsNullOrWhiteSpace(label.text) => label.text,
                TextField textField when !string.IsNullOrWhiteSpace(textField.label) => textField.label,
                Toggle toggle when !string.IsNullOrWhiteSpace(toggle.label) => toggle.label,
                _ => element.name
            };
        }

        private static string InferValue(VisualElement element)
        {
            switch (element)
            {
                case Toggle toggle:
                    return toggle.value ? "On" : "Off";
                case Slider slider:
                    return slider.value.ToString("0.##");
                case DropdownField dropdown:
                    return dropdown.value;
                case IntegerField integerField:
                    return integerField.value.ToString();
                case Label label:
                    return label.text;
                default:
                    return string.Empty;
            }
        }

        private static string InferHint(VisualElement element)
        {
            if (element == null)
                return string.Empty;

            if (!string.IsNullOrWhiteSpace(element.tooltip))
                return element.tooltip;

            return element switch
            {
                Button => "Activate",
                Toggle => "Toggle on or off",
                DropdownField => "Open list",
                Slider => "Adjust value",
                ScrollView => "Scrollable content",
                _ => string.Empty
            };
        }

        private void WatchRoot(VisualElement root, bool includeStaticText)
        {
            foreach (WatchedRoot watchedRoot in watchedRoots)
            {
                if (ReferenceEquals(watchedRoot.Root, root))
                    return;
            }

            WatchedRoot watch = new WatchedRoot
            {
                Root = root,
                IncludeStaticText = includeStaticText
            };

            watch.GeometryChangedHandler = _ =>
            {
                RegisterFocusableDescendantsNow(watch.Root, watch.IncludeStaticText);
                Refresh();
            };

            root.RegisterCallback<GeometryChangedEvent>(watch.GeometryChangedHandler);
            watchedRoots.Add(watch);
        }

        private void RefreshWatchedRoots()
        {
            foreach (WatchedRoot watchedRoot in watchedRoots)
                RegisterFocusableDescendantsNow(watchedRoot.Root, watchedRoot.IncludeStaticText);
        }

        private void RegisterFocusableDescendantsNow(VisualElement root, bool includeStaticText)
        {
            if (root == null)
                return;

            RegisterCandidate(root, includeStaticText);

            foreach (VisualElement child in root.Children())
                RegisterFocusableDescendantsNow(child, includeStaticText);
        }

        private void RegisterCandidate(VisualElement element, bool includeStaticText)
        {
            AccessibilityRole role = ResolveRole(element, includeStaticText);
            if (role == AccessibilityRole.None)
                return;

            RegisterElement(
                element,
                role,
                onInvoked: ResolveInvokedHandler(element, role),
                stateProvider: () => InferState(element));
        }

        private static AccessibilityRole ResolveRole(VisualElement element, bool includeStaticText)
        {
            if (element == null)
                return AccessibilityRole.None;

            string requestedRole = TryReadStringProperty(element, "accessibilityRole");
            if (!string.IsNullOrWhiteSpace(requestedRole)
                && Enum.TryParse(requestedRole, ignoreCase: true, out AccessibilityRole parsedRole))
            {
                return parsedRole;
            }

            if (element is Button)
                return AccessibilityRole.Button;
            if (element is Toggle)
                return AccessibilityRole.Toggle;
            if (element is Slider)
                return AccessibilityRole.Slider;
            if (element is DropdownField)
                return AccessibilityRole.Dropdown;
            if (element is TextField || element is IntegerField)
                return AccessibilityRole.TextField;
            if (element is ScrollView)
                return AccessibilityRole.ScrollView;
            if (element is Tab)
                return AccessibilityRole.TabButton;
            if (element is TabView)
                return AccessibilityRole.TabBar;
            if (element is ListView || element is MultiColumnListView)
                return AccessibilityRole.Container;
            if (element is Image)
                return AccessibilityRole.Image;
            if (element is Label labelLink && element.focusable && LooksLikeLink(labelLink))
                return AccessibilityRole.Button;
            if (element is Label label
                && includeStaticText
                && !IsInsideInteractiveControl(element)
                && !string.IsNullOrWhiteSpace(label.text))
            {
                return AccessibilityRole.StaticText;
            }

            return element.focusable ? AccessibilityRole.Container : AccessibilityRole.None;
        }

        private static bool LooksLikeLink(VisualElement element)
        {
            if (element == null)
                return false;

            return element.ClassListContains("tutorial-link")
                || (!string.IsNullOrWhiteSpace(element.name)
                    && element.name.IndexOf("Link", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static bool IsInsideInteractiveControl(VisualElement element)
        {
            for (VisualElement parent = element?.parent; parent != null; parent = parent.parent)
            {
                if (parent is Button || parent is Toggle || parent is DropdownField || parent is TextField || parent is Slider)
                    return true;
            }

            return false;
        }

        private static Func<bool> ResolveInvokedHandler(VisualElement element, AccessibilityRole role)
        {
            if (element == null)
                return null;

            if (element is Toggle toggle)
            {
                return () =>
                {
                    toggle.value = !toggle.value;
                    return true;
                };
            }

            if (role == AccessibilityRole.Button || role == AccessibilityRole.TabButton)
                return () => element is Button ? InvokeAsSubmit(element) : InvokeAsClick(element);

            if (role == AccessibilityRole.Dropdown)
                return () => InvokeAsSubmit(element);

            return null;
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

        private static string TryReadStringProperty(object target, string propertyName)
        {
            if (target == null)
                return string.Empty;

            PropertyInfo property = target.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
            if (property == null)
                return string.Empty;

            object value = property.GetValue(target);
            return value?.ToString() ?? string.Empty;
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
