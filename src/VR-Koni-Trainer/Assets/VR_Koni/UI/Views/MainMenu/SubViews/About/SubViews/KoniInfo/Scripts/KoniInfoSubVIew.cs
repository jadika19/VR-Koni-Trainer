using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Helper;

namespace VR_Koni.UI.Views.MainMenu.SubViews.About.SubViews.KoniInfo.Scripts
{
    public class KoniInfoSubView: IUIView
    {
        public VisualElement RootElement { get; set; }
        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
        }

        public void SubscribeToEvents()
        {
            
        }

        public void UnsubscribeFromEvents()
        {
            
        }

        public void ResetViewSelections()
        {
            
        }
    }
}
