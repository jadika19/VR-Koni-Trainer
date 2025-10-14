using UnityEngine.Localization;
using VR_Koni.UI.Common.Scripts.Helper;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views.TutorialsViews
{
    public interface ITutorialsView : IUIView
    {
        public string ViewNameString { get; }
        public LocalizedString ViewName { get; }
    }
}
