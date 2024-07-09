using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using VR_Koni.HeightAdjustment;

namespace VR_Koni.GUI.Popups
{
    

public class LoadHeightAdjuster: MonoBehaviour
{
    [SerializeField] private HeightAdjustmentMenu heightAdjustmentMenu;
    void Start()
    {
        heightAdjustmentMenu.ShowMenu();
    }
}
}
