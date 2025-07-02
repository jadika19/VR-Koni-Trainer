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
        private Button lessonsButton;
        private Button learningObjectivesButton;
        private VisualElement cards;
        
        
        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            
            lessonsButton = rootElement.Q<Button>("LessonsButton");
            lessonsButton.AddToClassList("selected");
            learningObjectivesButton = rootElement.Q<Button>("LearningObjectivesButton");
            
            cards = rootElement.Q<ScrollView>().Q("Content");
            
        }
        public void SubscribeToEvents()
        {
            lessonsButton.RegisterCallback<ClickEvent>(OnLessonsButtonClick);
            learningObjectivesButton.RegisterCallback<ClickEvent>(OnLearningObjectivesButtonClick);
            foreach (VisualElement card in cards.Children())
            {
                card.RegisterCallback<ClickEvent>(_ => OnCardClick(card));
            }
        }

        public void UnsubscribeFromEvents()
        {
            lessonsButton.UnregisterCallback<ClickEvent>(OnLessonsButtonClick);
            learningObjectivesButton.UnregisterCallback<ClickEvent>(OnLearningObjectivesButtonClick);
            foreach (VisualElement card in cards.Children())
            {
                card.UnregisterCallback<ClickEvent>(_ => OnCardClick(card));
            }
        }

        public void ResetViewSelections()
        {
            
        }
        private void OnLessonsButtonClick(ClickEvent evt)
        {
            RootElement.Q("Lessons").style.display = DisplayStyle.Flex;
            lessonsButton.AddToClassList("selected");
            RootElement.Q("LearningObjectives").style.display = DisplayStyle.None;
            learningObjectivesButton.RemoveFromClassList("selected");
        }

        private void OnLearningObjectivesButtonClick(ClickEvent evt)
        {
            RootElement.Q("Lessons").style.display = DisplayStyle.None;
            lessonsButton.RemoveFromClassList("selected");
            RootElement.Q("LearningObjectives").style.display = DisplayStyle.Flex;
            learningObjectivesButton.AddToClassList("selected");
        }

        private void OnCardClick(VisualElement card)
        {
            Debug.Log($"Card clicked: {card.name}");
            string lessonName = card.name;
            int lessonNumber = int.Parse(lessonName.Replace("Lesson", ""));
            PlayerPrefs.SetInt("lesson", lessonNumber);

            const string SCENE_NAME = "Tutorials_Start_In_VR_Scene";
            ApplicationManager.StartIEnumerator(SceneHelper.LoadScene(SCENE_NAME, LoadSceneMode.Single));
            
        }
    }
}
