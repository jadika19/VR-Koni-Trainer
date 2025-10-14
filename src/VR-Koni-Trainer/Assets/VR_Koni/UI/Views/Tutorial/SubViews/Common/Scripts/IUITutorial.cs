using System.Collections.Generic;
using UnityEngine;
using VR_Koni.UI.Common.Scripts.Helper;

namespace VR_Koni.UI.Views.Tutorial.SubViews.Common.Scripts
{
    public interface IUITutorial : IUIView
    {
        public string GetTutorialTitle();
        List<IUILesson> AllLessonSubViews { get; set; }

        public void SetStep(int step)
        {
            foreach (IUILesson lesson in AllLessonSubViews)
            {
                step = lesson.SetStep(step);
              
                if (step <= 0)
                {
                    SwitchToSubView(lesson);
                    break;
                }
            }
            
        }
        
        public void SwitchToSubView(IUILesson selectedLesson)
        {
            foreach (IUILesson lesson in AllLessonSubViews)
            {
                lesson.RootElement.SetIsVisible(false);
            }
            selectedLesson.RootElement.SetIsVisible(true);
        }
    }
}
