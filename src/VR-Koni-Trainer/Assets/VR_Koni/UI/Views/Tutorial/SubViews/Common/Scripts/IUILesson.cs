using System.Collections.Generic;
using UnityEditor;
using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Helper;

namespace VR_Koni.UI.Views.Tutorial.SubViews.Common.Scripts
{
    public interface IUILesson : IUIView
    {
        List<IUITask> AllTaskSubViews { get; set; }
        
        
        public int SetStep(int step)
        {
            if (AllTaskSubViews.Count >= step)
            {
                SwitchToSubView(AllTaskSubViews[step - 1]);
            }
            return step - AllTaskSubViews.Count;
        }
        

        private void SwitchToSubView(IUITask selectedTask)
        {
            foreach (IUITask task in AllTaskSubViews)
            {
                task.RootElement.SetIsVisible(false);
            }
            selectedTask.RootElement.SetIsVisible(true);
        }
    }
}
