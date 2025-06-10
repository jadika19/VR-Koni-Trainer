using UnityEngine;
using UnityEngine.UI;
using VR_Koni.GUI.HeightAdjustment;

namespace VR_Koni.GUI.Results
{
    public class ResultMenu : FadingMenu
    {
        [SerializeField] private ResultVictoryMenu resultsVictory;
        [SerializeField] private ResultLoseMenu resultsLose;

        [SerializeField] private Button[] repeatOperationButtons = new Button[2];
        [SerializeField] private Button[] backToMenuButtons = new Button[2];

        private void Start()
        {
            HideMenu(true);
            BindButtons();
        }

        private void BindButtons()
        {
            foreach (Button button in repeatOperationButtons)
            { 
                button.onClick.AddListener(GameManager.Instance.RestartOperation);
            }

            foreach (Button button in backToMenuButtons)
            {
                button.onClick.AddListener(() => {
                    GameManager.Instance.RestartOperation();
                    ApplicationManager.SwitchToMainMenu();
                });
            }
        }

        private void OnEnable()
        {
            GameManager.Instance.OnGameStateChanged += OnGameStateChanged;
        }

        private void OnDisable()
        {
            GameManager.Instance.OnGameStateChanged -= OnGameStateChanged;
        }

        private void OnGameStateChanged(GameManager.GameState newState)
        {
            switch (newState)
            {
                case GameManager.GameState.OperationDone:
                case GameManager.GameState.OperationFailed:
                    ShowMenu();
                    resultsVictory.HideMenu(true);
                    resultsLose.ShowMenu();
                    HeightAdjustmentMenu.Hide();
                    break;
                case GameManager.GameState.OperationOngoing:
                    HideMenu();
                    break;
            }
        }
    }
}
