using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class BottomActionBar2D : BaseMenu
    {
        [SerializeField] private Toggle toggleStartVR;
        [SerializeField] private Toggle toggleLogout;
        [SerializeField] private Toggle toggleCloseSimulator;

        void Start()
        {
            toggleStartVR.onValueChanged.AddListener(delegate { GUIManager.Instance.LoadGameScene(); });
            toggleLogout.onValueChanged.AddListener(delegate
            {
                DataManager.Instance.LogOutUser();
                GUIManager.Login.ShowNewLoginMenu();
            });
            toggleCloseSimulator.onValueChanged.AddListener(delegate { GUIManager.Popups2D.ShowCloseApplicationPopup(); });
        }
    }
}
