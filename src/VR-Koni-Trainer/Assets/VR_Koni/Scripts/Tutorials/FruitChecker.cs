using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;

public class FruitChecker : MonoBehaviour
{
    public XRGrabInteractable fruit1;
    public XRGrabInteractable fruit2;
    public XRGrabInteractable fruit3;
    public XRGrabInteractable fruit4;
    public Button nextButton3_2;
    public Button nextButton3_3;

    private bool fruit1Grabbed = false;
    private bool fruit2Grabbed = false;
    private bool fruit3Grabbed = false;
    private bool fruit4Grabbed = false;
    
    public GameObject task3_2;
    public GameObject task3_3;
    public GameObject magnifier;
    
    void Update()
    {
        if (IsTask3_2Active())
        {
            fruit1.gameObject.SetActive(true);
            fruit2.gameObject.SetActive(true);
            fruit3.gameObject.SetActive(true);
        }

        if (IsTask3_3Active())
        {
            fruit4.gameObject.SetActive(true);
            magnifier.gameObject.SetActive(false);
        }
    } 

    void Start()
    {
        nextButton3_2.gameObject.SetActive(false);
        nextButton3_3.gameObject.SetActive(false);
        fruit1.gameObject.SetActive(false);
        fruit2.gameObject.SetActive(false);
        fruit3.gameObject.SetActive(false);
        fruit4.gameObject.SetActive(false);

        fruit1.selectEntered.AddListener(OnFruit1Grabbed);
        fruit2.selectEntered.AddListener(OnFruit2Grabbed);
        fruit3.selectEntered.AddListener(OnFruit3Grabbed);
        fruit4.selectEntered.AddListener(OnFruit4Grabbed);
    }

    private void OnDestroy()
    {
        fruit1.selectEntered.RemoveListener(OnFruit1Grabbed);
        fruit2.selectEntered.RemoveListener(OnFruit2Grabbed);
        fruit3.selectEntered.RemoveListener(OnFruit3Grabbed);
        fruit3.selectEntered.RemoveListener(OnFruit4Grabbed);
    }

    void OnFruit1Grabbed(SelectEnterEventArgs args)
    {
        fruit1Grabbed = true;
        CheckAllFruitsGrabbed3_2();
    }

    void OnFruit2Grabbed(SelectEnterEventArgs args)
    {
        fruit2Grabbed = true;
        CheckAllFruitsGrabbed3_2();
    }

    void OnFruit3Grabbed(SelectEnterEventArgs args)
    {
        fruit3Grabbed = true;
        CheckAllFruitsGrabbed3_2();
    }
    
    void OnFruit4Grabbed(SelectEnterEventArgs args)
    {
        fruit4Grabbed = true;
        CheckAllFruitsGrabbed3_3();
    }
    
    void CheckAllFruitsGrabbed3_2()
    {
        if (fruit1Grabbed && fruit2Grabbed && fruit3Grabbed && IsTask3_2Active())
        {
            nextButton3_2.gameObject.SetActive(true);
        }
    }
    
    void CheckAllFruitsGrabbed3_3()
    {
        if (fruit4Grabbed && IsTask3_3Active())
        {
            nextButton3_3.gameObject.SetActive(true);
        }
    }

    bool IsTask3_2Active()
    {
        return task3_2 != null && task3_2.activeSelf;
    }
    
    bool IsTask3_3Active()
    {
        return task3_3 != null && task3_3.activeSelf;
    }
}
