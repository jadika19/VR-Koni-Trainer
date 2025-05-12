using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.GUI.UI_Toolkit.Helper;
using VR_Koni.GUI.UI_Toolkit.Tutorials.Views;

namespace VR_Koni.GUI.UI_Toolkit.Tutorials
{
    public class TutorialsScreenManager : UIManager
    {
        private ITutorialsView[] allViews;
        private readonly TutorialsSimulationView simulationView = new();
        private readonly TutorialsStartInVRView startInVRView = new();
        private readonly TutorialsStatisticsView statisticsView = new();
        
        private Button[] tutorialButtons;
        private Button startInVRButton;
        private Button simulationButton;
        private Button statisticsButton;
        private Button mainMenuButton;

        public override void SetupVisualElements(VisualElement rootElement)
        {
            allViews = new ITutorialsView[]
            {
                startInVRView, simulationView, statisticsView
            };
            
            startInVRView.SetupVisualElements(rootElement.Q("StartInVRView"));
            simulationView.SetupVisualElements(rootElement.Q("SimulationView"));
            statisticsView.SetupVisualElements(rootElement.Q("StatisticsView"));

            startInVRButton = rootElement.Q<Button>("StartInVRButton");
            simulationButton = rootElement.Q<Button>("SimulationButton");
            statisticsButton = rootElement.Q<Button>("StatisticsButton");
            tutorialButtons = new []
            {
                startInVRButton, simulationButton, statisticsButton
            };
            mainMenuButton = rootElement.Q<Button>("MainMenuButton");

            LoadPreviousScene();
        }
        
        public override void SubscribeToEvents()
        {
            startInVRButton.RegisterCallback<ClickEvent, ITutorialsView>(SwitchToView, startInVRView);
            simulationButton.RegisterCallback<ClickEvent, ITutorialsView>(SwitchToView, simulationView);
            statisticsButton.RegisterCallback<ClickEvent, ITutorialsView>(SwitchToView, statisticsView);
            
            mainMenuButton.RegisterCallback<ClickEvent>(OnMainMenuButtonClick);
            foreach (ITutorialsView view in allViews)
            {
                view.SubscribeToEvents();
            }
        }

        public override void UnsubscribeFromEvents()
        {
            startInVRButton.UnregisterCallback<ClickEvent, ITutorialsView>(SwitchToView);
            simulationButton.UnregisterCallback<ClickEvent, ITutorialsView>(SwitchToView);
            statisticsButton.UnregisterCallback<ClickEvent, ITutorialsView>(SwitchToView);
            
            mainMenuButton.UnregisterCallback<ClickEvent>(OnMainMenuButtonClick);
            
            foreach (ITutorialsView view in allViews)
            {
                view.UnsubscribeFromEvents();
            }
        }

        public override void ResetViewSelections()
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
                    simulationButton.AddToClassList("selected");
                    break;
                case "StatisticsView":
                    statisticsButton.AddToClassList("selected");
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
        private void OnMainMenuButtonClick(ClickEvent evt) => ApplicationManager.SwitchToMainMenu();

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
