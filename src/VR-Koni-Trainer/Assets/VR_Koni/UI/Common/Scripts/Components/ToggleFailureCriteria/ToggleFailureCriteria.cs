using UnityEditor.Localization.Plugins.XLIFF.V20;
using UnityEngine.Localization;
using UnityEngine.UIElements;

using VR_Koni.OperationRoom;
using VR_Koni.UserData;

namespace VR_Koni.UI.Common.Scripts.Components.ToggleFailureCriteria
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
            AdminOperationSettings settings = DataManager.Instance.AdminSettings;

            scrollView = new ScrollView
            {
                mode = ScrollViewMode.Vertical,
            };
            foreach (FailureChecker.LoseCriteria fc in AdminOperationSettings.ConfigurableLoseCriteria)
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
            scrollView.style.display = DisplayStyle.None;
        }
    }
}
