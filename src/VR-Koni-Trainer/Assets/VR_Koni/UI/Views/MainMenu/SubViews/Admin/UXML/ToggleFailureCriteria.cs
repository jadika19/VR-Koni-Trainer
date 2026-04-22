using System;
using UnityEngine.UIElements;
using VR_Koni.Domain;
using VR_Koni.OperationRoom;

namespace VR_Koni.UI.Components.ToggleFailureCriteria
{
    [UxmlElement]
    public partial class ToggleFailureCriteria : VisualElement
    {
        private ScrollView scrollView;

        public ToggleFailureCriteria()
        {
            RegisterCallback<DetachFromPanelEvent>(OnDetach);
        }

        /// <summary>
        /// Builds the failure-criteria toggle list from the given settings.
        /// Must be called from the admin view after the element is found in the visual tree.
        /// </summary>
        /// <param name="settings">Admin operation settings to read/write.</param>
        /// <param name="onSave">Called whenever a toggle changes; caller is responsible for persisting settings.</param>
        public void Initialize(AdminOperationSettings settings, Action onSave)
        {
            scrollView?.RemoveFromHierarchy();
            scrollView = new ScrollView { mode = ScrollViewMode.Vertical };

            foreach (LoseCriteria fc in AdminOperationSettings.ConfigurableLoseCriteria)
            {
                Toggle tmp = new Toggle
                {
                    text = FailureChecker.GetLoseCriteriaAsString(fc),
                    value = settings.IsLoseCriteriaEnabled(fc),
                };
                tmp.SetBinding("text", FailureChecker.GetLocalizedString(fc));
                tmp.AddToClassList("unity-toggle");
                tmp.RegisterValueChangedCallback(e =>
                {
                    settings.SetLoseCriteriaEnabled(fc, e.newValue);
                    onSave?.Invoke();
                });
                scrollView.Add(tmp);
            }

            Add(scrollView);
        }

        private void OnDetach(DetachFromPanelEvent evt)
        {
            if (scrollView == null) return;
            scrollView.style.display = DisplayStyle.None;
        }
    }
}
