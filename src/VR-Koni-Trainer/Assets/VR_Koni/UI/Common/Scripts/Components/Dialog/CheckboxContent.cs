using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace VR_Koni.UI.Common.Scripts.Components.Dialog
{
    /// <summary>
    /// CheckboxContent as additional content for the Dialog Component
    /// </summary>
    public class CheckboxContent : VisualElement
    {
        public static readonly string ussClassName = "checkbox-content";
        public static readonly string labelClassName = "checkbox-content__label";
        public static readonly string toggleClassName = "checkbox-content__toggle";

        private readonly Toggle toggle;

        /// <summary>
        /// check box value
        /// </summary>
        public bool Value => toggle.value;

        public CheckboxContent(LocalizedString label, bool defaultValue = false, bool interactable = true)
        {
            AddToClassList(ussClassName);

            toggle = new Toggle();
            toggle.AddToClassList(toggleClassName);
            toggle.value = defaultValue;
            toggle.SetEnabled(interactable);
            Add(toggle);
            
            var labelElement = new Label();
            labelElement.AddToClassList(labelClassName);
            if (label != null)
            {
                labelElement.text = label.GetLocalizedString();
            }
            Add(labelElement);

            
        }

        /// <summary>
        /// Set checkbox value
        /// </summary>
        public void SetValue(bool value)
        {
            toggle.value = value;
        }

        /// <summary>
        /// Enable/Disable checkbox
        /// </summary>
        public void SetInteractable(bool interactable)
        {
            toggle.SetEnabled(interactable);
        }
    }
}
