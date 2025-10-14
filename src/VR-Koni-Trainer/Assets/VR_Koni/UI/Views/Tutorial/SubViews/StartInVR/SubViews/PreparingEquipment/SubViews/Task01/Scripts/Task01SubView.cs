using UnityEngine.UIElements;
using VR_Koni.UI.Views.Tutorial.SubViews.Common.Scripts;

namespace VR_Koni.UI.Views.Tutorial.SubViews.StartInVR.SubViews.PreparingEquipment.SubViews.Task01.Scripts
{
    public class Task01SubView : IUITask
    {
        public VisualElement RootElement { get; private set; }
        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
        }

        public void SubscribeToEvents()
        {
            throw new System.NotImplementedException();
        }

        public void UnsubscribeFromEvents()
        {
            throw new System.NotImplementedException();
        }

        public void ResetViewSelections()
        {
            throw new System.NotImplementedException();
        }
    }
}
