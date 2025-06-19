using System.Linq;
using TMPro;
using UnityEngine;
using VR_Koni.Audio;
using VR_Koni.UserData;

namespace VR_Koni.GUI.Results
{
    public class ResultVictoryMenu : FadingMenu
    {
        [Header("Labels")]
        [SerializeField] private TextMeshProUGUI labelLletzScore;
        [SerializeField] private TextMeshProUGUI labelMaxDepth;
        [SerializeField] private TextMeshProUGUI labelContactDuration;
        [Header("Audio")]
        [SerializeField] private AudioSourceFade victoryAudio;
        [SerializeField] private GameObject soundSourceVictory;

        private void OnEnable()
        {
            GameManager.Instance.OnGameStateChanged += SetResults;
        }

        private void OnDisable()
        {
            GameManager.Instance.OnGameStateChanged -= SetResults;
        }

        public new void ShowMenu()
        {
            base.ShowMenu();
            soundSourceVictory.SetActive(true);
            victoryAudio.Play();
        }
        
        public new void HideMenu(bool skipFading)
        {
            base.HideMenu(skipFading);
            soundSourceVictory.SetActive(false);
            victoryAudio.enabled = false;
        }

        private void SetResults(GameManager.GameState newState)
        {
            if(DataManager.Instance.CurrentUser.Surgeries.Count < 1)
            {
                Debug.Log("No surgeries found for the current user.");
                return;
            }
            Surgery s = DataManager.Instance.CurrentUser.Surgeries.Last();
            labelLletzScore.text = s.LLETZ.ToString();
            labelMaxDepth.text = s.MaxDepthInMM.ToString("F2") + " mm";
            labelContactDuration.text = s.ContactTimeInSeconds.ToString("F2") + " s";
        }
    }
}
