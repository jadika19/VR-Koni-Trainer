using System.Globalization;
using TMPro;
using UnityEngine;
using UserData;

namespace VR_Koni
{
    public class ResultStatisticsMenu : BaseMenu
    {
        [SerializeField] private TextMeshProUGUI labelLletzScore;
        [SerializeField] private TextMeshProUGUI labelMaxDepth;
        [SerializeField] private TextMeshProUGUI labelNumCutsResult;
        [SerializeField] private TextMeshProUGUI labelContactDuration;
        [SerializeField] private TextMeshProUGUI labelVolume;
        [SerializeField] private TextMeshProUGUI labelDurationSlingTurnedOn;
        [SerializeField] private TextMeshProUGUI labelDateOfOperation;

        public void ShowValues(Surgery s)
        {
            labelLletzScore.text = s.LLETZ.ToString();
            labelMaxDepth.text = s.MaxDepth.ToString("F3") + " mm";
            // labelOperationResult.text = gameState.ToString();
            labelNumCutsResult.text = $"{s.NumOfCuts}";
            labelContactDuration.text = s.ContactTime.ToString("F3") + " s";
            labelVolume.text = s.Volume.ToString("F3") + " mm³";
            labelDurationSlingTurnedOn.text = s.OperationTime.ToString("F3") + " s";
            labelDateOfOperation.text = s.Date.ToString(CultureInfo.CurrentCulture);
        }
    }
}
