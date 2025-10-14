using UnityEngine.Localization;
using VR_Koni.UI.Common.Scripts.Helper;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts
{
    public interface IMainMenuView : IUIView
    {
        public LocalizedString ViewName { get; }
    }
}
