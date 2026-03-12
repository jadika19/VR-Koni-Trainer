using UnityEngine.UIElements;
using VR_Koni.UI.Base;

namespace VR_Koni.UI.Views.LoginRegister.SubViews.Dsgvo.Scripts
{
    public class DsgvoView : IUIView
    {
        public VisualElement RootElement { get; private set; }

        // Public for Presenter
        public Label GoBackLabel { get; private set; }

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement  = rootElement;
            GoBackLabel  = rootElement.Q<Label>("GoBackToRegisterScreenLabel");
            ResetViewSelections();
        }

        public void SubscribeToEvents()
        {
            // Navigation is wired by DsgvoPresenter
        }

        public void UnsubscribeFromEvents()
        {
            // Navigation is unwired by DsgvoPresenter on Dispose
        }

        public void ResetViewSelections()
        {
        }
    }
}
