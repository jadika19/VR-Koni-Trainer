using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class StatisticsLessonsManager : MonoBehaviour
{
    [SerializeField] private UIDocument uiDoc;
    private VisualElement rootElement;
    private Button prevLessonButton;
    private Button nextLessonButton;
    private Button endTutorialButton;
    private List<VisualElement> lessons;
    private int currentLessonIndex;
    
    private void OnEnable()
    {
        uiDoc = GetComponent<UIDocument>();
        rootElement = uiDoc.rootVisualElement;

        // Initialisiere die Lektionen
        lessons = new List<VisualElement>();
        for (int i = 1; i <= 7; i++)
        {
            lessons.Add(rootElement.Q($"Lesson{i}"));
        }

        // Setze die aktuelle Lektion auf die erste Lektion
        currentLessonIndex = 0;
        lessons[currentLessonIndex].style.display = DisplayStyle.Flex;

        // Initialisiere die Buttons
        prevLessonButton = rootElement.Q("PrevLesson") as Button;
        nextLessonButton = rootElement.Q("NextLesson") as Button;
        endTutorialButton = rootElement.Q("EndTutorial") as Button;

        // Registriere die ClickEvents
        prevLessonButton.RegisterCallback<ClickEvent>(OnPrevLessonButtonClick);
        nextLessonButton.RegisterCallback<ClickEvent>(OnNextLessonButtonClick);

        // Aktualisiere die Sichtbarkeit der Buttons
        UpdateButtonVisibility();
    }

    private void OnDisable()
    {
        // Deregistriere die ClickEvents
        prevLessonButton.UnregisterCallback<ClickEvent>(OnPrevLessonButtonClick);
        nextLessonButton.UnregisterCallback<ClickEvent>(OnNextLessonButtonClick);
    }

    private void OnPrevLessonButtonClick(ClickEvent evt)
    {
        // Blende die aktuelle Lektion aus und gehe zur vorherigen Lektion
        lessons[currentLessonIndex].style.display = DisplayStyle.None;
        currentLessonIndex--;
        lessons[currentLessonIndex].style.display = DisplayStyle.Flex;

        // Aktualisiere die Sichtbarkeit der Buttons
        UpdateButtonVisibility();
    }

    private void OnNextLessonButtonClick(ClickEvent evt)
    {
        // Blende die aktuelle Lektion aus und gehe zur nächsten Lektion
        lessons[currentLessonIndex].style.display = DisplayStyle.None;
        currentLessonIndex++;
        lessons[currentLessonIndex].style.display = DisplayStyle.Flex;

        // Aktualisiere die Sichtbarkeit der Buttons
        UpdateButtonVisibility();
    }

    private void UpdateButtonVisibility()
    {
        // Verstecke den "PrevLesson" Button, wenn es sich um die erste Lektion handelt
        prevLessonButton.style.visibility = (currentLessonIndex == 0) ? Visibility.Hidden : Visibility.Visible;

        // Verstecke den "NextLesson" Button und zeige den "EndTutorial" Button, wenn es sich um die letzte Lektion handelt
        if (currentLessonIndex == lessons.Count - 1)
        {
            nextLessonButton.style.display = DisplayStyle.None;
            endTutorialButton.style.display = DisplayStyle.Flex;
        }
        else
        {
            nextLessonButton.style.display = DisplayStyle.Flex;
            endTutorialButton.style.display = DisplayStyle.None;
        }
    }
}
