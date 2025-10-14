using System.Collections.Generic;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.UI.Views.Tutorial.SubViews.Common.Scripts;

namespace VR_Koni.UI.Views.Tutorial.SubViews.Simulation.Scripts
{
    public class SimulationSubView : IUITutorial
    {
        public VisualElement RootElement { get; private set; }
        
        private readonly LocalizedString tutorialTitle = new()
        {
            TableReference = "Tutorials",
            TableEntryReference = "TutorialSimulationTitle"
        };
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
            
        }

        public int CurrentLessonIndex { get; set; }

        public string GetTutorialTitle()
        {
            return tutorialTitle.GetLocalizedString();
        }

        public List<IUILesson> AllLessonSubViews { get; set; }
        
        public void NextStep()
        {
            throw new System.NotImplementedException();
        }

        public void PreviousStep()
        {
            throw new System.NotImplementedException();
        }
    }
}
