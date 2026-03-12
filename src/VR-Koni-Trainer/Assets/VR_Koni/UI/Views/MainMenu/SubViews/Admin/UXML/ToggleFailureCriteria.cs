using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.Domain;
using VR_Koni.OperationRoom;
using VR_Koni.UserData;

namespace VR_Koni.UI.Components.ToggleFailureCriteria
{
    [UxmlElement]
    public partial class ToggleFailureCriteria : VisualElement
    {
        private ScrollView scrollView;
        public ToggleFailureCriteria()
        {
            RegisterCallback<AttachToPanelEvent>(OnAttach);
            RegisterCallback<DetachFromPanelEvent>(OnDetach);
        }

        private void OnAttach(AttachToPanelEvent AttachToPanelEvent)
        {
            if (!Application.isPlaying) return;
            var settings = DataManager.Instance.AdminSettings;

            scrollView = new ScrollView
            {
                mode = ScrollViewMode.Vertical,
            };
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
                    bool isOn = e.newValue;
                    settings.SetLoseCriteriaEnabled(fc, isOn);
                    DataManager.Instance.SaveAdminOperationSettings();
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
