using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;


namespace VR_Koni.GUI.UI_Toolkit.Tutorials.SimulationTutorial 
{
    public class SimulationLessonManager: MonoBehaviour
    { 
        public Tutorial3StepManager stepManager;
        [SerializeField]
        List<GameObject> fruits = new List<GameObject>();
        
        void Start()
        {
            Debug.Log("Start");
            SetPlayerVariantInMainSceneInactive(true);
            SetCurrentLessonIndexFromPrefs();
        }

        private void OnEnable()
        {
            Debug.Log("OnEnable");
            SetCurrentLessonIndexFromPrefs();
        }
        
        private void SetPlayerVariantInMainSceneInactive(bool isInactive)
        {
            if (SceneManager.GetSceneByName("MainScene").isLoaded)
            {
                foreach (GameObject rootGameObject in SceneManager.GetSceneByName("MainScene").GetRootGameObjects())
                {
                    if (rootGameObject.name == "PlayerVariant")
                    {
                        rootGameObject.SetActive(!isInactive);
                        break;
                    }
                }
            }
        }

        public void OnEndTutorialButtonClick()
        {
            SetPlayerVariantInMainSceneInactive(false);
            string currentSceneName = SceneManager.GetActiveScene().name;
            PlayerPrefs.SetString("PreviousScene", currentSceneName);
            GUIManager.Instance.SwitchScene("Tutorials_Scene", SceneManager.GetActiveScene().name);
        }
       
        private void SetCurrentLessonIndexFromPrefs()
        {
            if (PlayerPrefs.HasKey("lesson"))
            {
                int lessonNumber = PlayerPrefs.GetInt("lesson") - 1; // Convert to 0-based index;
                Debug.Log("Lesson number: " + lessonNumber);
                stepManager.setM_CurrentLessonIndex(lessonNumber);
                if (lessonNumber == 3)
                {
                    Debug.Log("in if");
                    foreach (GameObject fruit in fruits)
                    {
                        //Debug.Log("frucht", fruit.);

                        fruit.SetActive(true);
                    }
                }
            }
            else
            {
                stepManager.setM_CurrentLessonIndex(0);
            }
        }
    }

    
}
