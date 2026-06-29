using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.Core.UI;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Home.Scripts
{
    public class MainMenuHomeView : IMainMenuView
    {
        public LocalizedString ViewName => new LocalizedString { TableReference = ProjectConstants.StringTableMainMenu, TableEntryReference = "Home.View.Title" };
        public VisualElement RootElement { get; private set; }

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
        }

        public void SubscribeToEvents() {}

        public void UnsubscribeFromEvents() {}

        public void ResetViewSelections() {}
    }
}
