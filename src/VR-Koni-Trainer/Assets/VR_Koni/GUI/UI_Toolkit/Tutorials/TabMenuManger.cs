using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class TabMenuManger
{
    private VisualElement activeMainPanelTemplate;
    private Button button;
    private ScrollViewManager scrollViewManager;

    public void SetActiveMainPanelTemplate(VisualElement mainPanelTemplateName)
    {
        activeMainPanelTemplate = mainPanelTemplateName;
        activeMainPanelTemplate.style.display = DisplayStyle.Flex;
        button = activeMainPanelTemplate.Q("LessonsButton") as Button;
        button.RegisterCallback<ClickEvent>(OnLessonsButtonClick);
        button = activeMainPanelTemplate.Q("LearningObjectivesButton") as Button;
        button.RegisterCallback<ClickEvent>(OnLearningObjectivesButtonClick);
        Debug.Log(activeMainPanelTemplate.name);
        
        scrollViewManager = new ScrollViewManager();
        scrollViewManager.SetRootElement(mainPanelTemplateName);
    }

    public void OnLessonsButtonClick(ClickEvent evt)
    {
        Debug.Log("Lessons Button pressed");
        activeMainPanelTemplate.Q("LessonsTabContentTemplate").style.display = DisplayStyle.Flex;
        activeMainPanelTemplate.Q("LearningObjectivesTabContentTemplate").style.display = DisplayStyle.None;
        
    }

    public void OnLearningObjectivesButtonClick(ClickEvent evt)
    {
        Debug.Log("Learning Objectives Button pressed");
        activeMainPanelTemplate.Q("LessonsTabContentTemplate").style.display = DisplayStyle.None;
        activeMainPanelTemplate.Q("LearningObjectivesTabContentTemplate").style.display = DisplayStyle.Flex;
    }
}
