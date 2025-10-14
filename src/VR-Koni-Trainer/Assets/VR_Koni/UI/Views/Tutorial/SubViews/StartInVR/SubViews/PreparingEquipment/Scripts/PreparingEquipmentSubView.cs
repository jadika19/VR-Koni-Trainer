using System.Collections.Generic;
using UnityEngine.UIElements;
using VR_Koni.UI.Views.Tutorial.SubViews.Common.Scripts;
using VR_Koni.UI.Views.Tutorial.SubViews.StartInVR.SubViews.PreparingEquipment.SubViews.Task01.Scripts;
using VR_Koni.UI.Views.Tutorial.SubViews.StartInVR.SubViews.PreparingEquipment.SubViews.Task02.Scripts;

namespace VR_Koni.UI.Views.Tutorial.SubViews.StartInVR.SubViews.PreparingEquipment.Scripts
{
    public class PreparingEquipmentSubView : IUILesson
    {
        private Task01SubView task01SubView = new();
        private Task02SubView task02SubView = new();
        
        public VisualElement RootElement { get; private set; }
        
        public void SetupVisualElements(VisualElement rootElement)
        {   
            RootElement = rootElement;
            
            AllTaskSubViews = new List<IUITask>()
            {
                task01SubView,
                task02SubView
            };
            
            task01SubView.SetupVisualElements(RootElement.Q("task01SubView"));
            task02SubView.SetupVisualElements(RootElement.Q("task02SubView"));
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
        
        public List<IUITask> AllTaskSubViews { get; set; }
        public int CurrentTaskIndex { get; set; }
        
    }
}
