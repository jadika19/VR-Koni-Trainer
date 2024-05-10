using System.Globalization;
using TMPro;
using UnityEngine;
using VR_Koni.UserData;

namespace VR_Koni.GUI.MainMenu.Statistics
{
    public class StatisticsLastAttemptMenu : FadingMenu
    {
        [SerializeField] private TextMeshProUGUI labelLletzScore;
        [SerializeField] private TextMeshProUGUI labelMaxDepth;
        [SerializeField] private TextMeshProUGUI labelNumberOfCuts;
        [SerializeField] private TextMeshProUGUI labelContactDuration;
        [SerializeField] private TextMeshProUGUI labelVolume;
        [SerializeField] private TextMeshProUGUI labelDurationSlingTurnedOn;
        [SerializeField] private TextMeshProUGUI labelDateOfOperation;

        public void SetSurgery(Surgery s)
        {
            labelDateOfOperation.text = s.Date.ToString(CultureInfo.CurrentCulture);
            labelLletzScore.text = s.LLETZ.ToString();
            labelMaxDepth.text = s.MaxDepth.ToString("F3") + " mm";
            labelNumberOfCuts.text = $"{s.NumOfCuts}";
            labelContactDuration.text = s.ContactTime.ToString("F3") + " s";
            labelVolume.text = s.Volume.ToString("F3") + " mm³";
            labelDurationSlingTurnedOn.text = s.OperationTime.ToString("F3") + " s"; //TODO: not correct time
        }

        public void SetNoSurgery()
        {
            //TODO: how should no Surgery be displayed?
            Debug.Log("no Surgery found");
            labelDateOfOperation.text = "--.--.----";
            labelLletzScore.text = "--";
            labelMaxDepth.text = "- mm";
            labelNumberOfCuts.text = "--";
            labelContactDuration.text = "--:-- s";
            labelVolume.text = "-- mm³";
            labelDurationSlingTurnedOn.text = "--:-- s";
        }
    }
}
