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
        // Start is called before the first frame update
        void Start()
        {
            toggleStartOperation.onValueChanged.AddListener(delegate { GUIPresenter.Instance.LoadGameScene(); });
            toggleStartTutorial.onValueChanged.AddListener(delegate { GUIPresenter.Instance.LoadGameScene(); });
            toggleGoTo2DMenu.onValueChanged.AddListener(delegate
            {
                SceneManager.UnloadScene("VR_Koni_EmptyRoom");
                GUIPresenter.Instance.SetAreScreens3D(false);
                GUIPresenter.Instance.ShowHomeMenu();
            });
            toggleLogout.onValueChanged.AddListener(delegate
            {
                SceneManager.UnloadScene("VR_Koni_EmptyRoom");
                DataManager.Instance.LogOutUser();
                GUIPresenter.Instance.SetAreScreens3D(false);
                GUIPresenter.Instance.ShowNewLoginMenu();
            });
            toggleCloseSimulator.onValueChanged.AddListener(delegate
            {
                GUIPresenter.Instance.SetAreScreens3D(false);
                GUIPresenter.Instance.ShowCloseSimulatorPopup();
            });
        }
    }
}
