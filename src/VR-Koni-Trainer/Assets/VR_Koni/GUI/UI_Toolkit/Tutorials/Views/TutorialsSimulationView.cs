using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using VR_Koni.GUI.UI_Toolkit.Popup;

namespace VR_Koni.GUI.UI_Toolkit.Tutorials.Views
{
    public class TutorialsSimulationView : ITutorialsView
    {
        public string ViewNameString { get; } = "SimulationView";
        public LocalizedString ViewName => new LocalizedString
        {
            TableReference = "UIToolkitStringTableCollection",
            //TODO: Add to localization
            TableEntryReference = "TutorialsSimulationViewName"
        };
        public VisualElement RootElement { get; private set; }
        private Button lessonsButton;
        private Button learningObjectivesButton;
        private VisualElement cards;
        
//TODO: Add to localization; currently copied from MainMenuScreenManager
#region LocalizedStringsEnterVR

        private readonly LocalizedString popupHeaderEnterVRLocalized = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuScreenManagerEnterVRPopupHeader"
        };

        private readonly LocalizedString popupDescriptionEnterVRLocalized = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuScreenManagerEnterVRPopupDescription"
        };

        private readonly LocalizedString popupLeftButtonTextEnterVRLocalized = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuScreenManagerEnterVRPopUpLeftButtonText"
        };

        private readonly LocalizedString popupRightButtonTextEnterVRLocalized = new()
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuScreenManagerEnterVRPopUpRightButtonText"
        };

#endregion

        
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
            string lessonName = card.name;
            int lessonNumber = int.Parse(lessonName.Replace("Lesson", ""));
            PlayerPrefs.SetInt("lesson", lessonNumber);

            const string SCENE_NAME = "Tutorials_Simulation_Scene";
            //TODO: Add PopupUIDocument to the scene to make this work
            PopupScreenManager.Show(headerLocalized: popupHeaderEnterVRLocalized,
                                    descriptionLocalized: popupDescriptionEnterVRLocalized,
                                    leftButtonTextLocalized: popupLeftButtonTextEnterVRLocalized,
                                    actionLeft: null,
                                    rightButtonTextLocalized: popupRightButtonTextEnterVRLocalized,
                                    actionRight: () =>
                                    {
                                        UnsubscribeFromEvents(); // So no button can be pressed while loading
                                        ApplicationManager.StartIEnumerator(SceneHelper.LoadScene(SCENE_NAME, LoadSceneMode.Single));
                                    });
        }
    }
}
