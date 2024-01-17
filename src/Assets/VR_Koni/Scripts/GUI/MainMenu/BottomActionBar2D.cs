using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class BottomActionBar2D : BaseMenu
    {
        [SerializeField] private Toggle toggleStartVR;
        [SerializeField] private Toggle toggleLogout;
        [SerializeField] private Toggle toggleCloseSimulator;
        // Start is called before the first frame update
        void Start()
        {
            toggleStartVR.onValueChanged.AddListener(delegate
            {
                SceneManager.LoadScene("VR_Koni_EmptyRoom", LoadSceneMode.Additive);
                GUIPresenter.Instance.SetAreScreens3D(true);
                GUIPresenter.Instance.ShowHomeMenu();
            });
            toggleLogout.onValueChanged.AddListener(delegate
            {
                DataManager.Instance.LogOutUser();
                GUIPresenter.Instance.SetAreScreens3D(false);
                GUIPresenter.Instance.ShowNewLoginMenu();
            });
            toggleCloseSimulator.onValueChanged.AddListener(delegate { GUIPresenter.Instance.ShowCloseSimulatorPopup(); });
        }
    }
}
