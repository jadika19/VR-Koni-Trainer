using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class GUIPresenterResults : GUIPresenter
    {
        [SerializeField] private ResultConeMenu resultConeMenu;
        [SerializeField] private ResultChartMenu resultChartMenu;
        [SerializeField] private ResultStatisticsMenu resultStatisticsMenu;

        [SerializeField] private Button buttonRepeatOperation;
        [SerializeField] private Button buttonBackToMenu;


        private void Start()
        {
            HidePresenter(); // Results is by default not visible
            buttonRepeatOperation.onClick.AddListener(delegate { GUIManager.Instance.RestartGameScene(); });
            buttonBackToMenu.onClick.AddListener(delegate { GUIManager.Instance.LoadMainMenuScene(); });
        }

        public void HideAllMenus()
        {
            ShowPresenter();
            resultChartMenu.HideMenu();
            resultConeMenu.HideMenu();
            resultStatisticsMenu.HideMenu();
        }

        public void ShowConeMenu()
        {
            HideAllMenus();
            resultConeMenu.ShowMenu();
        }

        public void ShowStatisticsMenu()
        {
            HideAllMenus();
            resultStatisticsMenu.ShowValues(DataManager.Instance.CurrentUser.Surgeries.Last()); //TODO: fix this
            resultStatisticsMenu.ShowMenu();
            //for testing ShowValues
        }

        public void ShowChartMenu()
        {
            HideAllMenus();
            resultChartMenu.ShowMenu();
        }
    }
}
