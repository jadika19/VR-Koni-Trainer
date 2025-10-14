using UnityEngine.UIElements;

namespace VR_Koni.UI.Common.Scripts.Helper
{
    public interface IUIView
    {
        VisualElement RootElement { get; }
        void SetupVisualElements(VisualElement rootElement);
        void SubscribeToEvents();
        void UnsubscribeFromEvents();

        /// <summary>
        /// Resets the view layout and subviews to its original state.
        /// </summary>
        void ResetViewSelections();
    }
}
