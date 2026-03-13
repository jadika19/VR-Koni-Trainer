using UnityEngine.Localization;
using VR_Koni.UI.Base;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts
{
    public interface IMainMenuView : IUIView
    {
        public LocalizedString ViewName { get; }
    }
}
