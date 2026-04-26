using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.Core.UI;
using VR_Koni.GUI;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Guide.Scripts
{
    public class MainMenuGuideView : IMainMenuView
    {
        public LocalizedString ViewName => new LocalizedString { TableReference =  ProjectConstants.UiToolKitLocalizationTableName, TableEntryReference = "MainMenuGuideViewName" };
        
        public VisualElement RootElement { get; private set; }

        public void SetupVisualElements(VisualElement rootElement) => RootElement = rootElement;

        public void SubscribeToEvents() {}

        public void UnsubscribeFromEvents() {}

        public void ResetViewSelections() {}
    }
}
