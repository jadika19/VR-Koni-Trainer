using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace VR_Koni.UI.Base
{
    /// <summary>
    /// Manipulator added to a form's root VisualElement.
    /// Intercepts keyboard events from child TextFields (via TrickleDown) and provides:
    ///   Tab         → focus next field
    ///   Shift+Tab   → focus previous field
    ///   Enter       → focus next field, or invoke <paramref name="onSubmit"/> on the last field
    ///   NavigationSubmitEvent (XR controller) → same as Enter
    /// </summary>
    public class FormNavigationManipulator : Manipulator
    {
        private readonly TextField[] fields;
        private readonly Action onSubmit;

        /// <param name="onSubmit">Called when Enter is pressed on the last field.</param>
        /// <param name="fields">Fields in tab order.</param>
        public FormNavigationManipulator(Action onSubmit, params TextField[] fields)
        {
            this.onSubmit = onSubmit;
            this.fields   = fields;
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            target.RegisterCallback<NavigationSubmitEvent>(OnNavigationSubmit, TrickleDown.TrickleDown);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            target.UnregisterCallback<NavigationSubmitEvent>(OnNavigationSubmit, TrickleDown.TrickleDown);
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            bool isEnter = evt.keyCode is KeyCode.Return or KeyCode.KeypadEnter;
            bool isTab   = evt.keyCode == KeyCode.Tab;
            if (!isEnter && !isTab) return;

            int idx = FieldIndexOf(evt.target as VisualElement);
            if (idx < 0) return;

            if (isTab)
            {
                int next = evt.shiftKey ? idx - 1 : idx + 1;
                if (next >= 0 && next < fields.Length)
                    fields[next].Focus();
            }
            else // Enter
            {
                if (idx == fields.Length - 1) onSubmit?.Invoke();
                else fields[idx + 1].Focus();
            }

            evt.StopPropagation();
            evt.StopImmediatePropagation();
        }

        private void OnNavigationSubmit(NavigationSubmitEvent evt)
        {
            int idx = FieldIndexOf(evt.target as VisualElement);
            if (idx < 0) return;

            if (idx == fields.Length - 1) onSubmit?.Invoke();
            else fields[idx + 1].Focus();

            evt.StopPropagation();
            evt.StopImmediatePropagation();
        }

        // evt.target may be an inner element of the TextField (e.g. the text input child),
        // so walk up via Contains() to find the owning field.
        private int FieldIndexOf(VisualElement source)
        {
            if (source == null) return -1;
            for (int i = 0; i < fields.Length; i++)
                if (fields[i] == source || fields[i].Contains(source))
                    return i;
            return -1;
        }
    }
}
