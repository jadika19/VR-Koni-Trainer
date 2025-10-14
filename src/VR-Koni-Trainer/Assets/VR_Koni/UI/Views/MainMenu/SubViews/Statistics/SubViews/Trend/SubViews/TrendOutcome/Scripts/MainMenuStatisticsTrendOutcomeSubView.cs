using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Components.Charts;
using VR_Koni.UI.Common.Scripts.Helper;
using VR_Koni.UserData;
using PieChart = VR_Koni.UI.Common.Scripts.Components.Charts.PieChart;


namespace VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Trend.SubViews.TrendOutcome.Scripts
{
    public class MainMenuStatisticsTrendOutcomeSubView : IUIView
    {
        private PieChart winLossPieChart;
        private PieChart lletzScorePieChart;

        public LocalizedString ViewName => new LocalizedString();

        public VisualElement RootElement { get; private set; }

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            winLossPieChart = rootElement.Q<PieChart>("WinLossPieChart");
            lletzScorePieChart = rootElement.Q<PieChart>("LLETZScorePieChart");
            
            AddDataToPieCharts();
        }
        private void AddDataToPieChart(PieChart chart, string legend, float value, Color color)
        {
            chart.AddData(legend, value, color);
        }
       



        private void AddDataToPieCharts()
        {
            if (DataManager.Instance.CurrentUser != null && DataManager.Instance.CurrentUser.Surgeries.Count != 0)
            {
                List<Surgery> surgeries = DataManager.Instance.CurrentUser.Surgeries;
                
                    int LLETZScore1 = surgeries.Count(s => s.LLETZ >= 0 && s.LLETZ < 4);
                    int LLETZScore2 = surgeries.Count(s => s.LLETZ >= 4 && s.LLETZ < 6);
                    int LLETZScore3 = surgeries.Count(s => s.LLETZ >= 6 && s.LLETZ < 8);
                    int LLETZScore4 = surgeries.Count(s => s.LLETZ >= 8);

                    //Count how often a certain score was reached and then add the data to the corresponding PieChart
                    AddDataToPieChart(lletzScorePieChart, " " + LLETZScore1 + "x " + "0-3", LLETZScore1, ChartColors.GetColor(1));
                    AddDataToPieChart(lletzScorePieChart, " " +LLETZScore2 + "x " + "4-5", LLETZScore2, ChartColors.GetColor(2));
                    AddDataToPieChart(lletzScorePieChart, " " +LLETZScore3 + "x " + "6-7", LLETZScore3, ChartColors.GetColor(3));
                    AddDataToPieChart(lletzScorePieChart, " " +LLETZScore4 + "x " + ">8", LLETZScore4, ChartColors.GetColor(4));
               
                    int surgeryLoss = surgeries.Count(s => s.GetFailureReasons().Length > 0);
                    int surgeryWin = surgeries.Count(s => s.GetFailureReasons().Length == 0 ); 
                        
                    AddDataToPieChart(winLossPieChart, surgeryLoss + "x " , surgeryLoss, ChartColors.GetColor(4));
                    AddDataToPieChart(winLossPieChart, surgeryWin + "x ", surgeryWin, ChartColors.GetColor(3));
                
            }
        }


        

        public void SubscribeToEvents()
        {
            
        }

        public void UnsubscribeFromEvents()
        {
            
        }

        public void ResetViewSelections() {}
    }
}
