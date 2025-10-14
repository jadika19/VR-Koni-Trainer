using System.Collections.Generic;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Helper;
using VR_Koni.UI.Views.Tutorial.SubViews.Common.Scripts;
using VR_Koni.UI.Views.Tutorial.SubViews.StartInVR.SubViews.PreparingEquipment.Scripts;
using VR_Koni.UI.Views.Tutorial.SubViews.StartInVR.SubViews.PreparingHeadset.Scripts;

namespace VR_Koni.UI.Views.Tutorial.SubViews.StartInVR.Scripts
{
    public class StartInVRSubView : IUITutorial
    {
        private PreparingEquipmentSubView preparingEquipmentSubView = new();
        private PreparingHeadsetSubView preparingHeadsetSubView = new();
        public VisualElement RootElement { get; private set; }

        private readonly LocalizedString tutorialTitle = new()
        {
            TableReference = "Tutorials",
            TableEntryReference = "TutorialVRTitle"
        };
       
        public void SetupVisualElements(VisualElement rootElement)
        {   
            RootElement = rootElement;
            
            AllLessonSubViews = new List<IUILesson>
            {
                preparingEquipmentSubView,
                preparingHeadsetSubView
            };
            
            preparingEquipmentSubView.SetupVisualElements(RootElement.Q("preparingEquipmentSubView"));
            preparingHeadsetSubView.SetupVisualElements(RootElement.Q("preparingHeadsetSubView"));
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
        
        
    }
}
