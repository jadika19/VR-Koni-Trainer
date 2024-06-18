using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
public class StartInVRManager : MonoBehaviour
{
    public VisualTreeAsset[] tutorialPrefabs; // Array to hold all tutorial UXML assets

    private VisualElement root;
    private int currentIndex = 0;

    private void OnEnable()
    {
        var uiDocument = GetComponent<UIDocument>();
        if (uiDocument != null)
        {
            root = uiDocument.rootVisualElement;
            LoadTutorial(currentIndex);
        }
        else
        {
            Debug.LogError("UIDocument component not found on the GameObject.");
        }
    }

    public void LoadNextTutorial()
    {
        if (currentIndex < tutorialPrefabs.Length - 1)
        {
            LoadTutorial(currentIndex + 1);
        }
    }

    public void LoadPreviousTutorial()
    {
        if (currentIndex > 0)
        {
            LoadTutorial(currentIndex - 1);
        }
    }

    private void LoadTutorial(int index)
    {
        if (root == null)
        {
            Debug.LogError("Root VisualElement is null.");
            return;
        }

        root.Clear(); // Clear the current UI

        VisualElement tutorial = tutorialPrefabs[index].CloneTree();
        root.Add(tutorial);

        // Set up button click events
        Button nextButton = tutorial.Q<Button>("nextTaskButton");
        if (nextButton != null)
        {
            nextButton.clicked += LoadNextTutorial;
        }

        Button prevButton = tutorial.Q<Button>("previousTaskButton");
        if (prevButton != null)
        {
            prevButton.clicked += LoadPreviousTutorial;
        }

        currentIndex = index;
    }
}
