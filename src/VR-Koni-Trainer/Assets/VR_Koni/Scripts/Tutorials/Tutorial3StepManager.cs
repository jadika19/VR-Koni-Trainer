using System.Collections;
using System.Collections.Generic;
using System;
using System.Linq;
using UnityEngine;
using TMPro;

public class Tutorial3StepManager : MonoBehaviour
{

    [SerializeField]
    static List<GameObject> m_StepList = new List<GameObject>();

    static int m_CurrentStepIndex = 0;

    void Start()
    {
        m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson1/Task1.1")); 
        m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson2/Task2.1")); 
        m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson2/Task2.2")); 
        m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson2/Task2.3")); 
        m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson2/Task2.4")); 
        //m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson3/Task3.1")); 
        //m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson3/Task3.2")); 
        m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson4/Task4.1")); 
        m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson4/Task4.2")); 
        m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson5/Task5.1")); 
    }
    void InitializeTutorialObjects(int test)
    {
        switch (test)
        {
            case 0: m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson1/Task1.1")); break;
            case 2: m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson2/Task2.1")); break;
            case 3: m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson2/Task2.2")); break;
            case 4: m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson2/Task2.3")); break;
            case 5: m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson2/Task2.4")); break;
            
            case 6: m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson4/Task4.1")); break;
            case 7: m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson4/Task4.2")); break;
            case 8: m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson5/Task5.1")); break;
            /*
            case 6: m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson3/Task3.1")); break;
            case 7: m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson3/Task3.2")); break;
            case 8: m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson4/Task4.1")); break;
            case 9: m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson4/Task4.2")); break;
            case 10: m_StepList.Add(GameObject.Find("UI/PositionUI/Lesson5/Task5.1")); break;
            */
            
        }
    }

    public void Next()
    {
        if (m_StepList[m_CurrentStepIndex] == null || m_StepList[m_CurrentStepIndex + 1] == null)
        {
            InitializeTutorialObjects(m_CurrentStepIndex);
        }
        m_StepList[m_CurrentStepIndex].SetActive(false);
        m_CurrentStepIndex++;
        m_StepList[m_CurrentStepIndex].SetActive(true);
    }

    public void Previous()
    {
        if (m_StepList[m_CurrentStepIndex] == null || m_StepList[m_CurrentStepIndex - 1] == null)
        {
            InitializeTutorialObjects(m_CurrentStepIndex);
        }
        m_StepList[m_CurrentStepIndex].SetActive(false);
        m_CurrentStepIndex--;
        m_StepList[m_CurrentStepIndex].SetActive(true);
    }
}
