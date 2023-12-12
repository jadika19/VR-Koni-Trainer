using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class MainMenu : BaseMenu
    {
        [SerializeField] private Button buttonNewGame;
        [SerializeField] private Button buttonAllStatistics;
        [SerializeField] private Button buttonSettings;
        [SerializeField] private Button buttonLogout;
        [SerializeField] private Button buttonQuitApplication;

        private void Start()
        {
            buttonNewGame.onClick.AddListener(delegate { GUIPresenter.Instance.LoadGameScene(); });
            //buttonAllStatistics.onClick.AddListener(delegate { GUIPresenter.Instance.ShowAllStatisticsMenu(); });
            //buttonSettings.onClick.AddListener(delegate { GUIPresenter.Instance.ShowSettingsMenu(); });
            buttonLogout.onClick.AddListener(LogoutUser);
            buttonQuitApplication.onClick.AddListener(Application.Quit);
        }

        private void LogoutUser() {
            DataManager.Instance.LogOutUser();
            //GUIPresenter.Instance.LoadLoginScene();
        }
    }
}
