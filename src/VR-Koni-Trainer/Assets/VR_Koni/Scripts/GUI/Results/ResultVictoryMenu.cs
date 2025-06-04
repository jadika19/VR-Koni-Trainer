using TMPro;
using UnityEngine;
using VR_Koni.UserData;

namespace VR_Koni.GUI.Results
{
    public class ResultVictoryMenu : FadingMenu
    {
        [SerializeField] private TextMeshProUGUI labelLletzScore;
        [SerializeField] private TextMeshProUGUI labelMaxDepth;
        [SerializeField] private TextMeshProUGUI labelContactDuration;
        private void OnEnable()
        {
            GameManager.Instance.OnGameStateChanged += SetResults;
        }

        private void OnDisable()
        {
            GameManager.Instance.OnGameStateChanged -= SetResults;
        }

        private void SetResults(GameManager.GameState newState)
        {
            // TODO
            // Surgery s = DataManager.Instance.LastSurgery;

            // labelLletzScore.text = s.LLETZ.ToString();
            // labelMaxDepth.text = s.MaxDepthInMM.ToString("F3") + " mm";
            // labelContactDuration.text = s.ContactTime.ToString("F3") + " s";
        }
    }
}
