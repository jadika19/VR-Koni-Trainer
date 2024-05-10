using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VR_Koni.GUI.Graphs;
using VR_Koni.UserData;

namespace VR_Koni.GUI.Results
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
        [SerializeField] private LineRenderer cutDepthGraph;
        [SerializeField] private GraphAxis graphAxis;

        private Tuple<string, Action>[] views;
        private int currentViewIndex;

        private void Start()
        {
            views = new Tuple<string, Action>[]
            {
                new("Cone", () => resultConeMenu.ShowMenu()),
                new("Stats", () => {
                    resultStatisticsMenu.ShowMenu();
                    if (DataManager.Instance && DataManager.Instance.CurrentUser?.Surgeries != null)
                    {
                        Surgery lastSurgery = DataManager.Instance.CurrentUser.Surgeries.Last();
                        resultStatisticsMenu.ShowValues(lastSurgery);
                    }
                }),
                new("Charts", () => {
                    resultChartMenu.ShowMenu();
                    DisplayChartData();
                }),
            };

            buttonSwitchLeft.onClick.AddListener(() => { SwitchView(-2, -1, 0); });
            buttonSwitchRight.onClick.AddListener(() => { SwitchView(0, 1, 2); });

            buttonRepeatOperation.onClick.AddListener(() =>
            {
                GUIManager.Instance.RestartGameScene();
                cutDepthGraph.gameObject.SetActive(false);
                resultStatisticsMenu.DestroyCutObject();
            });
            buttonBackToMenu.onClick.AddListener(() =>
            {
                GUIManager.Instance.Load3DMainMenuScene();
                cutDepthGraph.gameObject.SetActive(false);
                resultStatisticsMenu.DestroyCutObject();
             });

            ShowStatisticsMenu();
        }

        private void DisplayChartData() {
            Surgery lastSurgery = DataManager.Instance.CurrentUser.Surgeries.Last();
            List<Tuple<float, float>> stuff = DataManager.Instance.CurrentUser.IsGuest() ? lastSurgery.CuttingData : lastSurgery.FetchCuttingDataFromDB();

            float listLength = stuff.Count;
            int halfWindowSize = (int) listLength / 100;
            int windowSize = halfWindowSize * 2;

            Vector3[] data = stuff.Select(
                (x, i) => new Vector3((i / listLength) - .5f, -((x.Item2 * 50f) - .5f), 0f)
            ).ToArray();

            // Debug.Log(string.Join("\n",data));

            for(int i = halfWindowSize; i < data.Length - halfWindowSize; i++)
            {
                float avg = 0f;
                for(int ii = -halfWindowSize; ii < halfWindowSize; ii++)
                {
                    avg += data[i + ii].y / windowSize;
                }
                data[i].y = avg;
            }

            try
            {
                data = data.Where((v, i) => i % halfWindowSize / 2 == 0).ToArray();
                cutDepthGraph.positionCount = data.Length;
                cutDepthGraph.SetPositions(data);
                cutDepthGraph.gameObject.SetActive(true);
            }
            catch (Exception ex)
            {
                Debug.Log(ex);
            }
            graphAxis.CreateGraphAxis(0, lastSurgery.OperationTime, 18, 0, "Time in seconds", "Depth in mm", true );
        }

        public void HideAllMenus()
        {
            ShowPresenter();
            resultChartMenu.HideMenu();
            resultConeMenu.HideMenu();
            cutDepthGraph.gameObject.SetActive(false);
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
