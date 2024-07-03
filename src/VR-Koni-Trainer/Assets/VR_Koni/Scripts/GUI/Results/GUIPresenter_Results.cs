using System;
using UnityEngine;
using UnityEngine.UI;

namespace VR_Koni.GUI.Results
{
    public class GUIPresenterResults : GUIPresenter
    {
        [SerializeField] private ResultVictoryMenu resultsVictory;
        [SerializeField] private ResultLooseMenu resultsLoose;
        
        [SerializeField] private Button buttonRepeatOperation;
        [SerializeField] private Button buttonBackToMenu;

        private GameManager.GameState gameState;
        
        private void Start()
        {
            buttonRepeatOperation.onClick.AddListener(() =>
            {
                GUIManager.Instance.RestartGameScene();
            });
            buttonBackToMenu.onClick.AddListener(() =>
            {
                GUIManager.Instance.Load3DMainMenuScene();
             });

            GameManager.OnGameStateChanged += SetGameState;
        }

        private void OnDisable()
        {
            GameManager.OnGameStateChanged -= SetGameState;
        }

        private void SetGameState(GameManager.GameState gSt)
        {
            gameState = gSt;
        }

        public void ShowStatisticsMenu()
        {
            ShowMenu();
            
            if (gameState == GameManager.GameState.Victory)
            {
                resultsLoose.HideMenu(true);
                resultsVictory.ShowMenu();
                return;
            }

            if (gameState == GameManager.GameState.Loose)
            {
                resultsVictory.HideMenu(true);
                resultsLoose.ShowMenu();
                return;
            }
        }
    }
}
