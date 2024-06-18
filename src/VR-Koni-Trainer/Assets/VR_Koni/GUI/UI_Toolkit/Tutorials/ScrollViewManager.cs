using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class ScrollViewManager
{
    private VisualElement rootElement;

    public void SetRootElement(VisualElement newRootElement)
    {
        rootElement = newRootElement;
        RegisterCardClickEvents();
    }

    private void RegisterCardClickEvents()
    {
        ScrollView scrollView = rootElement.Q<ScrollView>();
        VisualElement content = scrollView.Q("Content");
        foreach (VisualElement card in content.Children())
        {
            card.RegisterCallback<ClickEvent>(evt => OnCardClick(evt, card));
        }
    }

    private void OnCardClick(ClickEvent evt, VisualElement card)
    {
        string lessonName = card.name;
        PlayerPrefs.SetString("lesson", lessonName);

        string sceneName = "";
        switch (rootElement.name)
        {
            case "StartInVRMainPanelTemplate":
                sceneName = "Tutorials_Start_In_VR_Scene";
                break;
            case "SimulationMainPanelTemplate":
                sceneName = "Tutorials_Simulation_Scene";
                break;
            case "StatisticsMainPanelTemplate":
                sceneName = "Tutorials_Statistics_Scene";
                break;
        }
        
        SceneManager.LoadScene(sceneName);
    }
}
