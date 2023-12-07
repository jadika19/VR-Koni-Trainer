using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni
{
    public class StatisticsMenu : BaseMenu
    {
        [SerializeField] private Button buttonNewGame;
        [SerializeField] private Button buttonReturnToMainMenu;
        [SerializeField] private TextMeshProUGUI labelLletzScore;
        [SerializeField] private TextMeshProUGUI labelTime;
        [SerializeField] private TextMeshProUGUI labelContact;
        [SerializeField] private TextMeshProUGUI labelDateOfOperation;
        [SerializeField] private TextMeshProUGUI labelOperationSucces;

        void Start()
        {
            buttonNewGame.onClick.AddListener(delegate { GUIPresenter.Instance.LoadGameScene(); });
            buttonReturnToMainMenu.onClick.AddListener(delegate { GUIPresenter.Instance.LoadMainMenuScene(); });
        }
        public void ShowValues(int lletzScore, string timeOperation, string timeContact, GameState gameState)
        {
            labelLletzScore.text = $"LLETZ Score: {lletzScore}";
            labelContact.text = $"Contact Time: {timeContact} seconds";
            labelTime.text = $"Time in Operation: {timeOperation} seconds";
            labelOperationSucces.text = $"Operation was {gameState}";
            labelDateOfOperation.text = $"{DateTime.Now}";
        }
    }
}