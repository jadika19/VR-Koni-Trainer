using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class GUIPresenterResults : GUIPresenter
    {
        [SerializeField] private ResultConeMenu resultConeMenu;
        [SerializeField] private ResultChartMenu resultChartMenu;
        [SerializeField] private ResultStatisticsMenu resultStatisticsMenu;

        [SerializeField] private Button buttonSwitchLeft;
        [SerializeField] private TextMeshProUGUI buttonTextLeft;
        [SerializeField] private Button buttonSwitchRight;
        [SerializeField] private TextMeshProUGUI buttonTextRight;

        [SerializeField] private Button buttonRepeatOperation;
        [SerializeField] private Button buttonBackToMenu;

        private Tuple<string, Action>[] views;
        private int currentViewIndex;

        private void Start()
        {
            views = new Tuple<string, Action>[]
            {
                new("Cone", () => resultConeMenu.ShowMenu()), new("Statistics", () =>
                {
                    resultStatisticsMenu.ShowMenu();
                    if (DataManager.Instance && DataManager.Instance.CurrentUser?.Surgeries != null)
                        resultStatisticsMenu.ShowValues(DataManager.Instance.CurrentUser.Surgeries.Last());
                }),
                new("Charts", () => resultChartMenu.ShowMenu()),
            };

            buttonSwitchLeft.onClick.AddListener(() => { SwitchView(-2, -1, 0); });
            buttonSwitchRight.onClick.AddListener(() => { SwitchView(0, 1, 2); });

            buttonRepeatOperation.onClick.AddListener(() =>
            {
                GUIManager.Instance.RestartGameScene(); 
                resultStatisticsMenu.DestroyCutObject();
            });
            buttonBackToMenu.onClick.AddListener(() =>
            {
                GUIManager.Instance.Load3DMainMenuScene();
                resultStatisticsMenu.DestroyCutObject();
            });

            ShowStatisticsMenu();
        }

        public void HideAllMenus()
        {
            ShowPresenter();
            resultChartMenu.HideMenu();
            resultConeMenu.HideMenu();
            resultStatisticsMenu.HideMenu();
        }

        private void SwitchView(int leftOffset, int middleOffset, int rightOffset)
        {
            int leftIndex = GetNewViewIndex(leftOffset);
            int rightIndex = GetNewViewIndex(rightOffset);
            currentViewIndex = GetNewViewIndex(middleOffset);

            buttonTextLeft.text = views[leftIndex].Item1;
            buttonTextRight.text = views[rightIndex].Item1;

            HideAllMenus();
            views[currentViewIndex].Item2.Invoke();
            return;

            int GetNewViewIndex(int offset) => (currentViewIndex + views.Length + offset) % views.Length;
        }

        public void ShowStatisticsMenu()
        {
            currentViewIndex = 1;
            SwitchView(-1, 0, 1);
        }
    }
}
