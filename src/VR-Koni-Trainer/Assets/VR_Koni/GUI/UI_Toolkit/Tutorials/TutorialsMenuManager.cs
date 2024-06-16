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
    private Button button;
    private TabMenuManger tabMenuManger;

    private void OnEnable()
    {
        uiDoc = GetComponent<UIDocument>();
        rootElement = uiDoc.rootVisualElement;
        button = rootElement.Q("StartInVRButton") as Button;
        button.RegisterCallback<ClickEvent>(OnStartInVRButtonClick);
        button = rootElement.Q("SimulationButton") as Button;
        button.RegisterCallback<ClickEvent>(OnSimulationButtonClick);
        button = rootElement.Q("StatisticsButton") as Button;
        button.RegisterCallback<ClickEvent>(OnStatisticsButtonClick);
        button = rootElement.Q("MainMenuButton") as Button;
        button.RegisterCallback<ClickEvent>(OnMainMenuButtonClick);

        tabMenuManger = new TabMenuManger();
        tabMenuManger.SetActiveMainPanelTemplate(rootElement.Q("StartInVRMainPanelTemplate"));
    }

    private void OnDisable()
    {
        button = rootElement.Q("StartInVRButton") as Button;
        button.UnregisterCallback<ClickEvent>(OnStartInVRButtonClick);
        button = rootElement.Q("SimulationButton") as Button;
        button.UnregisterCallback<ClickEvent>(OnSimulationButtonClick);
        button = rootElement.Q("StatisticsButton") as Button;
        button.UnregisterCallback<ClickEvent>(OnStatisticsButtonClick);
        button = rootElement.Q("LessonsButton") as Button;
        button.UnregisterCallback<ClickEvent>(evt => tabMenuManger.OnLessonsButtonClick(evt));
        button = rootElement.Q("LearningObjectivesButton") as Button;
        button.UnregisterCallback<ClickEvent>(evt => tabMenuManger.OnLearningObjectivesButtonClick(evt));
        button = rootElement.Q("MainMenuButton") as Button;
        button.UnregisterCallback<ClickEvent>(OnMainMenuButtonClick);
    }
    
    private void OnStartInVRButtonClick(ClickEvent evt)
    {
        Debug.Log("Start in VR Button pressed");
        rootElement.Q("StartInVRMainPanelTemplate").style.display = DisplayStyle.Flex;
        rootElement.Q("SimulationMainPanelTemplate").style.display = DisplayStyle.None;
        rootElement.Q("StatisticsMainPanelTemplate").style.display = DisplayStyle.None;
        tabMenuManger.SetActiveMainPanelTemplate(rootElement.Q("StartInVRMainPanelTemplate"));
    }
    
    private void OnSimulationButtonClick(ClickEvent evt)
    {
        Debug.Log("Simulation Button pressed");
        rootElement.Q("StartInVRMainPanelTemplate").style.display = DisplayStyle.None;
        rootElement.Q("SimulationMainPanelTemplate").style.display = DisplayStyle.Flex;
        rootElement.Q("StatisticsMainPanelTemplate").style.display = DisplayStyle.None;
        tabMenuManger.SetActiveMainPanelTemplate(rootElement.Q("SimulationMainPanelTemplate"));
    }

    private void OnStatisticsButtonClick(ClickEvent evt)
    {
        Debug.Log("Statistics Button pressed");
        rootElement.Q("StartInVRMainPanelTemplate").style.display = DisplayStyle.None;
        rootElement.Q("SimulationMainPanelTemplate").style.display = DisplayStyle.None;
        rootElement.Q("StatisticsMainPanelTemplate").style.display = DisplayStyle.Flex;
        tabMenuManger.SetActiveMainPanelTemplate(rootElement.Q("StatisticsMainPanelTemplate"));
    }
    
    private void OnMainMenuButtonClick(ClickEvent evt)
    {
        SceneManager.LoadScene("MainScene");
    }
}
