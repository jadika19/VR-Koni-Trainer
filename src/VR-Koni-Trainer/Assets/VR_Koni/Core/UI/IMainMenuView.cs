using UnityEngine.Localization;
using VR_Koni.UI.Base;

namespace VR_Koni.Core.UI
{
    public interface IMainMenuView : IUIView
    {
        public LocalizedString ViewName { get; }
    }
}
