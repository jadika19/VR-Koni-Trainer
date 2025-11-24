using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views.TutorialsViews
{
    public class TutorialsStartInVRView : ITutorialsView
    {
        public string ViewNameString => "StartInVRView";

        public LocalizedString ViewName => new LocalizedString
        {
            TableReference = "UIToolkitStringTableCollection",
            //TODO: Add to localization
            TableEntryReference = "TutorialsStartInVRViewName"
        };
        public VisualElement RootElement { get; private set; }
        private VisualElement cards;
        
        
        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            RootElement.Q("Lessons").style.display = DisplayStyle.Flex;
            RootElement.Q("LearningObjectives").style.display = DisplayStyle.Flex;
            cards = rootElement.Q<ScrollView>().Q("Content");
            
        }
        public void SubscribeToEvents()
        {
            foreach (VisualElement card in cards.Children())
            {
                card.RegisterCallback<ClickEvent>(_ => OnCardClick(card));
            }

        }

        public void UnsubscribeFromEvents()
        {
            foreach (VisualElement card in cards.Children())
            {
                card.UnregisterCallback<ClickEvent>(_ => OnCardClick(card));
            }

        }

        public void ResetViewSelections()
        {
            
        }
        private void OnCardClick(VisualElement card)
        {
            string lessonName = card.name;
            int lessonNumber = int.Parse(lessonName.Replace("Lesson", ""));
            PlayerPrefs.SetInt("lesson", lessonNumber);

            const string SCENE_NAME = "Tutorials_Start_In_VR_Scene";
            ApplicationManager.StartIEnumerator(SceneHelper.LoadScene(SCENE_NAME, LoadSceneMode.Single));
            
        }

        
    }
}
