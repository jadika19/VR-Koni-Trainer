using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;


public class TutorialsMenuManager : MonoBehaviour
{
    [SerializeField] private UIDocument uiDoc;
    private VisualElement rootElement;
    private Button startInVRTutorialButton;
    private Button simulationTutorialButton;
    private Button statisticsTutorialButton;
    private Button mainMenuButton;
    private TabMenuManger tabMenuManger;

    private void OnEnable()
    {
        uiDoc = GetComponent<UIDocument>();
        rootElement = uiDoc.rootVisualElement;
        
        // Initialise the buttons
        startInVRTutorialButton = rootElement.Q("StartInVRButton") as Button;
        simulationTutorialButton = rootElement.Q("SimulationButton") as Button;
        statisticsTutorialButton = rootElement.Q("StatisticsButton") as Button;
        mainMenuButton = rootElement.Q("MainMenuButton") as Button;
        
        // Register the ClickEvent callbacks for the buttons
        startInVRTutorialButton.RegisterCallback<ClickEvent>(OnStartInVRButtonClick);
        simulationTutorialButton.RegisterCallback<ClickEvent>(OnSimulationButtonClick);
        statisticsTutorialButton.RegisterCallback<ClickEvent>(OnStatisticsButtonClick);
        mainMenuButton.RegisterCallback<ClickEvent>(OnMainMenuButtonClick);

        tabMenuManger = new TabMenuManger();
       
        if (PlayerPrefs.HasKey("PreviousScene"))
        {
            string previousSceneName = PlayerPrefs.GetString("PreviousScene");
            PlayerPrefs.DeleteKey("PreviousScene");

            switch (previousSceneName)
            {
                case "Tutorials_Start_In_VR_Scene":
                    showStartInVRTutorialOverview();
                    break;
                case "Tutorials_Simulation_Scene":
                    showSimulationTutorialOverview();
                    break;
                case "Tutorials_Statistics_Scene":
                    showStatisticsTutorialOverview();
                    break;
                default:
                    Debug.LogError("Unknown previous scene name.");
                    break;
            }
        }
        else
        {
            tabMenuManger.SetActiveMainPanelTemplate(rootElement.Q("StartInVRMainPanelTemplate"));
        }
    }

    private void OnDisable()
    {
        startInVRTutorialButton.UnregisterCallback<ClickEvent>(OnStartInVRButtonClick);
        simulationTutorialButton.UnregisterCallback<ClickEvent>(OnSimulationButtonClick);
        statisticsTutorialButton.UnregisterCallback<ClickEvent>(OnStatisticsButtonClick);
        mainMenuButton.UnregisterCallback<ClickEvent>(OnMainMenuButtonClick);
        Button button = rootElement.Q("LessonsButton") as Button;
        button.UnregisterCallback<ClickEvent>(evt => tabMenuManger.OnLessonsButtonClick(evt));
        button = rootElement.Q("LearningObjectivesButton") as Button;
        button.UnregisterCallback<ClickEvent>(evt => tabMenuManger.OnLearningObjectivesButtonClick(evt));
    }
    
    private void OnStartInVRButtonClick(ClickEvent evt)
    {
        Debug.Log("Start in VR Button pressed");
        showStartInVRTutorialOverview();
    }
    
    private void OnSimulationButtonClick(ClickEvent evt)
    {
        Debug.Log("Simulation Button pressed");
        showSimulationTutorialOverview();
    }

    private void OnStatisticsButtonClick(ClickEvent evt)
    {
        Debug.Log("Statistics Button pressed");
        showStatisticsTutorialOverview();
    }
    
    private void OnMainMenuButtonClick(ClickEvent evt)
    {
        SceneManager.LoadScene("MainScene");
    }

    private void showStartInVRTutorialOverview()
    {
        rootElement.Q("StartInVRMainPanelTemplate").style.display = DisplayStyle.Flex;
        rootElement.Q("SimulationMainPanelTemplate").style.display = DisplayStyle.None;
        rootElement.Q("StatisticsMainPanelTemplate").style.display = DisplayStyle.None;
        tabMenuManger.SetActiveMainPanelTemplate(rootElement.Q("StartInVRMainPanelTemplate"));
    }
    
    private void showSimulationTutorialOverview()
    {
        rootElement.Q("StartInVRMainPanelTemplate").style.display = DisplayStyle.None;
        rootElement.Q("SimulationMainPanelTemplate").style.display = DisplayStyle.Flex;
        rootElement.Q("StatisticsMainPanelTemplate").style.display = DisplayStyle.None;
        tabMenuManger.SetActiveMainPanelTemplate(rootElement.Q("SimulationMainPanelTemplate"));
    }
    
    private void showStatisticsTutorialOverview()
    {
        rootElement.Q("StartInVRMainPanelTemplate").style.display = DisplayStyle.None;
        rootElement.Q("SimulationMainPanelTemplate").style.display = DisplayStyle.None;
        rootElement.Q("StatisticsMainPanelTemplate").style.display = DisplayStyle.Flex;
        tabMenuManger.SetActiveMainPanelTemplate(rootElement.Q("StatisticsMainPanelTemplate"));
    }
}
