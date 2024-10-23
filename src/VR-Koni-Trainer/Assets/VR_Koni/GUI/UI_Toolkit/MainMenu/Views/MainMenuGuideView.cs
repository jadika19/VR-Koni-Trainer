using UnityEngine.UIElements;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views
{
    public class MainMenuGuideView : IMainMenuView
    {
        public string ViewName => "Starthilfe";
        public VisualElement RootElement { get; private set; }

        public void SetupVisualElements(VisualElement rootElement) => RootElement = rootElement;

        public void SubscribeToEvents() {}

        public void UnsubscribeFromEvents() {}

        public void ResetViewSelections() {}
    }
}
