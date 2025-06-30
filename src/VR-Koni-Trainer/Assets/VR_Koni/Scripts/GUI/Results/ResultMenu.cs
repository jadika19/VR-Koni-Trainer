using UnityEngine;
using UnityEngine.UI;
using VR_Koni.GUI.HeightAdjustment;
using VR_Koni.GUI.UI_Toolkit.MainMenu;
using VR_Koni.UserData;

namespace VR_Koni.GUI.Results
{
    public class ResultMenu : FadingMenu
    {
        [Header("Menus")]
        [SerializeField] private ResultVictoryMenu resultsVictory;
        [SerializeField] private ResultLoseMenu resultsLose;
        
        [Header("Buttons")]
        [SerializeField] private Button repeatOperationButton;
        [SerializeField] private Button backToMenuButton;

        private void Start()
        {
            HideMenu(true);
            BindButtons();
        }

        private void BindButtons()
        {
            repeatOperationButton.onClick.AddListener(GameManager.Instance.RestartOperation);
            backToMenuButton.onClick.AddListener(() => 
            {
                GameManager.Instance.RestartOperation();
                if (DataManager.Instance.CurrentUser.IsGuest())
                    ApplicationManager.SwitchToMainMenu();
                else
                    ApplicationManager.SwitchToMainMenu(MainMenuScreenManager.MainMenuView.Statistics);
            });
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
                    ShowMenu();
                    if (GameManager.Instance.loseCriteria.Count > 0)
                    {
                        resultsVictory.HideMenu(true);
                        resultsLose.ShowMenu();
                    }
                    else
                    {
                        resultsLose.HideMenu(true);
                        resultsVictory.ShowMenu();
                    }

                    HeightAdjustmentMenu.Hide();
                    break;
                case GameManager.GameState.OperationFailed:
                    ShowMenu();
                    resultsVictory.HideMenu(true);
                    resultsLose.ShowMenu();
                    HeightAdjustmentMenu.Hide();
                    break;
                case GameManager.GameState.OperationOngoing:
                    HideMenu();
                    HeightAdjustmentMenu.Show();
                    break;
            }
        }
    }
}
