using UnityEngine.Localization;
using VR_Koni.GUI.UI_Toolkit.Helper;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views.TutorialsViews
{
    public interface ITutorialsView : IUIView
    {
        public string ViewNameString { get; }
        public LocalizedString ViewName { get; }
    }
}
