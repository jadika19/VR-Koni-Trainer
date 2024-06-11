using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using TMPro;

public class Tutorial3StepManager : MonoBehaviour
{
    [Serializable]
    class Step
    {
        [SerializeField]
        public GameObject stepObject;
    }

    [SerializeField]
    List<Step> m_StepList = new List<Step>();

    int m_CurrentStepIndex = 0;

    public void Next()
    {

        print("NEXT");
        m_StepList[m_CurrentStepIndex].stepObject.SetActive(false);
        print(m_CurrentStepIndex + "set inactive");
        m_CurrentStepIndex = (m_CurrentStepIndex + 1) % m_StepList.Count;
        m_StepList[m_CurrentStepIndex].stepObject.SetActive(true);
        print(m_CurrentStepIndex + "set active");

    }
    /*
    public void Previous()
    {

        print("NEXT");
        m_StepList[m_CurrentStepIndex].stepObject.SetActive(false);
        print(m_CurrentStepIndex + "set inactive");
        m_CurrentStepIndex = (m_CurrentStepIndex + 1) % m_StepList.Count;
        m_StepList[m_CurrentStepIndex].stepObject.SetActive(true);
        print(m_CurrentStepIndex + "set active");

    }
    */
    public void Previous()
    {
        print("PREV");
        m_StepList[m_CurrentStepIndex].stepObject.SetActive(false);    
        print(m_CurrentStepIndex + "set inactive");
        m_CurrentStepIndex = (m_CurrentStepIndex - 1) % m_StepList.Count;
        m_StepList[m_CurrentStepIndex].stepObject.SetActive(true);
        print(m_CurrentStepIndex + "set active");
    //*/
    }
}
