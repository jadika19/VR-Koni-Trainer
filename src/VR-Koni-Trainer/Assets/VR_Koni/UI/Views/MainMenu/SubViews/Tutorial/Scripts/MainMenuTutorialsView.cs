using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.GUI.UI_Toolkit.MainMenu.Views.TutorialsViews;
using VR_Koni.UI.Common.Scripts.Helper;
using VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views
{
    public class MainMenuTutorialsView : IMainMenuView
    {
        public LocalizedString ViewName => new LocalizedString { TableReference =  ProjectConstants.UiToolKitLocalizationTableName, TableEntryReference = "MainMenuTutorialViewName" };
        public VisualElement RootElement { get; private set; }
        
        private ITutorialsView[] allViews;
        private readonly TutorialsSimulationView simulationView = new();
        private readonly TutorialsStartInVRView startInVRView = new();
        private readonly TutorialsStatisticsView statisticsView = new();
        
        private Button[] tutorialButtons;
        private Button startInVRButton;
        //private Button simulationButton;
        //private Button statisticsButton;
        

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            allViews = new ITutorialsView[]
            {
                startInVRView//, simulationView, statisticsView
            };
            
            foreach (ITutorialsView view in allViews)
            {
                view.SetupVisualElements(rootElement.Q(view.ViewNameString));
            }

            startInVRButton = rootElement.Q<Button>("StartInVRButton");
            //simulationButton = rootElement.Q<Button>("SimulationButton");
            //statisticsButton = rootElement.Q<Button>("StatisticsButton");
            tutorialButtons = new []
            {
                startInVRButton//, simulationButton, statisticsButton
            };
            
            LoadPreviousScene();
        }
        
        public void SubscribeToEvents()
        {
            startInVRButton.RegisterCallback<ClickEvent, ITutorialsView>(SwitchToView, startInVRView);
            //simulationButton.RegisterCallback<ClickEvent, ITutorialsView>(SwitchToView, simulationView);
            //statisticsButton.RegisterCallback<ClickEvent, ITutorialsView>(SwitchToView, statisticsView);
            
            foreach (ITutorialsView view in allViews)
            {
                view.SubscribeToEvents();
            }
        }

        public void UnsubscribeFromEvents()
        {
            startInVRButton.UnregisterCallback<ClickEvent, ITutorialsView>(SwitchToView);
            //simulationButton.UnregisterCallback<ClickEvent, ITutorialsView>(SwitchToView);
            //statisticsButton.UnregisterCallback<ClickEvent, ITutorialsView>(SwitchToView);
            
            foreach (ITutorialsView view in allViews)
            {
                view.UnsubscribeFromEvents();
            }
        }

        public void ResetViewSelections()
        {
            foreach (ITutorialsView view in allViews)
            {
                view.ResetViewSelections();
            }
        }
        
        private void SwitchToView(ClickEvent evt, ITutorialsView selectedView)
        {
            foreach (Button button in tutorialButtons)
            {
                button.RemoveFromClassList("selected");
            }
            switch (selectedView.ViewNameString)
            {
                case "StartInVRView":
                    startInVRButton.AddToClassList("selected");
                    break;
                case "SimulationView":
                    //simulationButton.AddToClassList("selected");
                    break;
                case "StatisticsView":
                    //statisticsButton.AddToClassList("selected");
                    break;
                default:
                    Debug.LogError("Unknown view name.");
                    break;
            }
            
            foreach (ITutorialsView view in allViews)
            {
                view.RootElement.SetIsVisible(false);
            }
            selectedView.ResetViewSelections();
            selectedView.RootElement.SetIsVisible(true);
        }
        
        private void LoadPreviousScene()
        {
            if (!PlayerPrefs.HasKey("PreviousScene"))
            {
                SwitchToView(null, startInVRView);
                return;
            }
            string previousSceneName = PlayerPrefs.GetString("PreviousScene");
            PlayerPrefs.DeleteKey("PreviousScene");
            switch (previousSceneName)
            {
                case "Tutorials_Start_In_VR_Scene":
                    SwitchToView(null, startInVRView);
                    break;
                case "Tutorials_Simulation_Scene":
                    SwitchToView(null, simulationView);
                    break;
                case "Tutorials_Statistics_Scene":
                    SwitchToView(null, statisticsView);
                    break;
                default:
                    Debug.LogError("Unknown previous scene name.");
                    break;
            }
        }
    }
}
