using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class BottomActionBar3D : BaseMenu
    {
        [SerializeField] private Toggle toggleStartOperation;
        [SerializeField] private Toggle toggleStartTutorial;
        [SerializeField] private Toggle toggleGoTo2DMenu;
        [SerializeField] private Toggle toggleLogout;
        [SerializeField] private Toggle toggleCloseSimulator;
        
        void Start()
        {
            toggleStartOperation.onValueChanged.AddListener(_ => GUIManager.Instance.LoadGameScene());
            toggleStartTutorial.onValueChanged.AddListener(_ => GUIManager.Instance.LoadGameScene());
            toggleGoTo2DMenu.onValueChanged.AddListener(delegate
            {
                GUIManager.Instance.ShowTakeOffHeadset();
                GUIManager.MainMenu.ShowHomeMenu();
            });
            toggleLogout.onValueChanged.AddListener(delegate
            {
                DataManager.Instance.LogOutUser();
                GUIManager.Instance.ShowTakeOffHeadset();
                GUIManager.Login.ShowNewLoginMenu();
            });
            toggleCloseSimulator.onValueChanged.AddListener(delegate
            {
                GUIManager.Popups2D.ShowCloseApplicationPopup();
            });
        }
    }
}
