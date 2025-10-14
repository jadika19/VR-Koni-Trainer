using System;
using System.Collections.Generic;
using UnityEngine.InputSystem.HID;
using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Helper;
using VR_Koni.UI.Views.Tutorial.SubViews.Common.Scripts;
using VR_Koni.UI.Views.Tutorial.SubViews.Simulation.Scripts;
using VR_Koni.UI.Views.Tutorial.SubViews.StartInVR.Scripts;

namespace VR_Koni.UI.Views.Tutorial.Scripts
{
    public class TutorialViewManager : UIManager
    {
        private int CurrentStepIndex = 0;
        private IUITutorial activeTutorial;
        
        private List<IUITutorial> allTutorialSubViews = new();
        private StartInVRSubView startInVRSubView = new();
        private SimulationSubView simulationSubView = new();
        
        private Button switchStartInVRButton;
        private Button switchSimulationButton;
        
        private Label lessonTitle;
        
        private Button mainMenuButton;
        private Button previousTaskButton;
        private Button nextTaskButton;

        private void Start()
        {
            SwitchToSubView(null, startInVRSubView);
        }

        public override void SetupVisualElements(VisualElement rootElement)
        {   
            
            startInVRSubView.SetupVisualElements(rootElement.Q("startInVrSubView")); 
            simulationSubView.SetupVisualElements(rootElement.Q("simulationSubView"));
            
            allTutorialSubViews = new List<IUITutorial>()
            {
                startInVRSubView,
                simulationSubView
            };
            
            
            switchStartInVRButton = rootElement.Q<Button>("vrTutorialButton");
            switchSimulationButton = rootElement.Q<Button>("simulationTutorialButton");

            lessonTitle = rootElement.Q<Label>("tutorialTitleLable");
            
            mainMenuButton = rootElement.Q<Button>("mainMenuButton");
            previousTaskButton = rootElement.Q<Button>("previousTaskButton");
            nextTaskButton = rootElement.Q<Button>("nextTaskButton");
        }

        public override void SubscribeToEvents()
        {
            switchStartInVRButton.RegisterCallback<ClickEvent, IUITutorial>(SwitchToSubView, startInVRSubView);
            switchSimulationButton.RegisterCallback<ClickEvent, IUITutorial>(SwitchToSubView, simulationSubView);
            
            mainMenuButton.clicked += OnMainMenuButtonClicked;
            previousTaskButton.clicked += OnPreviousTaskButtonClicked;
            nextTaskButton.clicked += OnNextTaskButtonClicked;
        }

        
        public override void UnsubscribeFromEvents()
        {
            switchStartInVRButton.UnregisterCallback<ClickEvent, IUITutorial>(SwitchToSubView);
            switchSimulationButton.UnregisterCallback<ClickEvent, IUITutorial>(SwitchToSubView);
            
            mainMenuButton.clicked -= OnMainMenuButtonClicked;
            previousTaskButton.clicked -= OnPreviousTaskButtonClicked;
            nextTaskButton.clicked -= OnNextTaskButtonClicked;
        }

        public override void ResetViewSelections()
        {
            
        }
        
        private void OnMainMenuButtonClicked()
        {
            ApplicationManager.SwitchToMainMenu();
        }
        
        private void OnPreviousTaskButtonClicked()
        {
            CurrentStepIndex--;
            activeTutorial.SetStep(CurrentStepIndex);
        }

        private void OnNextTaskButtonClicked()
        {
            CurrentStepIndex++;
            activeTutorial.SetStep(CurrentStepIndex);
        }

        private void SwitchToSubView(ClickEvent evt, IUITutorial selectedSubView)
        {
            foreach (IUITutorial subView in allTutorialSubViews)
            {
                subView.RootElement.SetIsVisible(false);
            }
            
            lessonTitle.text = selectedSubView.GetTutorialTitle();
            selectedSubView.ResetViewSelections();
            selectedSubView.RootElement.SetIsVisible(true);
            CurrentStepIndex = 1;
            selectedSubView.SetStep(CurrentStepIndex);
            activeTutorial = selectedSubView;
        }
    }
}
