using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts;
using VR_Koni.GUI;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Home.Scripts
{
    public class MainMenuHomeView : IMainMenuView
    {
        public LocalizedString ViewName => new LocalizedString { TableReference =  ProjectConstants.UiToolKitLocalizationTableName, TableEntryReference = "MainMenuHomeViewName" };
        public VisualElement RootElement { get; private set; }

        public void SetupVisualElements(VisualElement rootElement) => RootElement = rootElement;

        public void SubscribeToEvents() {}

        public void UnsubscribeFromEvents() {}

        public void ResetViewSelections() {}
    }
}
