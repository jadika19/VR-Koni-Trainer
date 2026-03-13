using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Components.Charts;
using VR_Koni.Domain;
using VR_Koni.UI.Base;
using VR_Koni.UserData;
using PieChart = VR_Koni.UI.Common.Scripts.Components.Charts.PieChart;


namespace VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Trend.SubViews.TrendOutcome.Scripts
{
    public class MainMenuStatisticsTrendOutcomeSubView : IUIView
    {
        private const string LocalizationTableName = "UIToolkitStringTableCollection";

        private static class LegendLocalizationKeys
        {
            public const string Success = "MainMenuStatisticsTrendOutcomeLegendSuccess";
            public const string Failure = "MainMenuStatisticsTrendOutcomeLegendFailure";
            public const string LletzGreen = "MainMenuStatisticsTrendOutcomeLegendLletzGreen";
            public const string LletzYellow = "MainMenuStatisticsTrendOutcomeLegendLletzYellow";
            public const string LletzRed = "MainMenuStatisticsTrendOutcomeLegendLletzRed";
        }

        private PieChart winLossPieChart;
        private PieChart lletzScorePieChart;

        public LocalizedString ViewName => new LocalizedString();

        public VisualElement RootElement { get; private set; }

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            winLossPieChart = rootElement.Q<PieChart>("WinLossPieChart");
            lletzScorePieChart = rootElement.Q<PieChart>("LLETZScorePieChart");
            winLossPieChart.TitleColor = Color.white;
            lletzScorePieChart.TitleColor = Color.white;
            
            AddDataToPieCharts();
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }
        private void AddDataToPieChart(PieChart chart, string legend, float value, Color color)
        {
            chart.AddData(legend, value, color);
        }
        
        private string BuildLegendLabel(string localizationKey, int count)
        {
            string localizedLabel =
                LocalizationSettings.StringDatabase.GetLocalizedString(LocalizationTableName, localizationKey);
            if (string.IsNullOrEmpty(localizedLabel))
            {
                localizedLabel = localizationKey;
            }
            return $"{localizedLabel}: {count}x";
        }
        
        private void AddDataToPieCharts()
        {
            if (DataManager.Instance.CurrentUser != null && DataManager.Instance.CurrentUser.Surgeries.Count != 0)
            {
                List<Surgery> surgeries = DataManager.Instance.CurrentUser.Surgeries;
                
                    int lletzScoreGreen = surgeries.Count(s => s.LLETZ >= 0 && s.LLETZ < 4);
                    int lletzScoreYellow = surgeries.Count(s => s.LLETZ >= 4 && s.LLETZ <= 8);
                    int lletzScoreRed = surgeries.Count(s => s.LLETZ > 8);

                    AddDataToPieChart(
                        lletzScorePieChart,
                        BuildLegendLabel(LegendLocalizationKeys.LletzGreen, lletzScoreGreen),
                        lletzScoreGreen,
                        ChartColors.Lime);
                    
                    AddDataToPieChart(
                        lletzScorePieChart,
                        BuildLegendLabel(LegendLocalizationKeys.LletzYellow, lletzScoreYellow),
                        lletzScoreYellow,
                        ChartColors.Yellow);
                    
                    AddDataToPieChart(
                        lletzScorePieChart,
                        BuildLegendLabel(LegendLocalizationKeys.LletzRed, lletzScoreRed),
                        lletzScoreRed,
                        ChartColors.Red);
               
                    int surgeryLoss = surgeries.Count(s => s.GetFailureReasons().Length > 0);
                    int surgeryWin = surgeries.Count(s => s.GetFailureReasons().Length == 0 ); 
                        
                    AddDataToPieChart(
                        winLossPieChart,
                        BuildLegendLabel(LegendLocalizationKeys.Success, surgeryWin),
                        surgeryWin,
                        ChartColors.Lime);
                    
                    AddDataToPieChart(
                        winLossPieChart,
                        BuildLegendLabel(LegendLocalizationKeys.Failure, surgeryLoss),
                        surgeryLoss,
                        ChartColors.Red);
                
            }
        }


        

        public void SubscribeToEvents() { }

        public void UnsubscribeFromEvents()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        private void OnLocaleChanged(Locale locale)
        {
            winLossPieChart.ClearData();
            lletzScorePieChart.ClearData();
            AddDataToPieCharts();
        }

        public void ResetViewSelections()
        {
            winLossPieChart.ClearData();
            lletzScorePieChart.ClearData();
            AddDataToPieCharts();
        }
    }
}
