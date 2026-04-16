using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni;
using VR_Koni.Audio;
using VR_Koni.UI.Base;
using VR_Koni.UI.Views.MainMenu.Scripts;

public class ResultScreenManager : UIManager
{
    public VisualElement rootElement { get; private set; }
    private Button repeatOperationButton;
    private Button backToMainMenuButton;

    private readonly LooseView looseView = new();
    private readonly SuccessView successView = new();
    
    [Header("Audio")]
    [SerializeField] private AudioSource successAudio;
    [SerializeField] private AudioSource looseAudio;
    
    public override void SetupVisualElements(VisualElement rootElement)
    {
        this.rootElement = rootElement;
        looseView.SetupVisualElements(rootElement.Q("LooseView"));
        successView.SetupVisualElements(rootElement.Q("SuccessView"));
        repeatOperationButton = rootElement.Q<Button>("RepeatOperationButton");
        backToMainMenuButton = rootElement.Q<Button>("MainMenuButton");
    }

    public override void SubscribeToEvents()
    {
        looseView.SubscribeToEvents();
        successView.SubscribeToEvents();
        repeatOperationButton.clicked += RepeatOperationButtonClicked;
        backToMainMenuButton.clicked += BackToMainMenuButtonClicked;

        GameManager.Instance.OnGameStateChanged += OnGameStateChanged;
    }

    public override void UnsubscribeFromEvents()
    {
        looseView.UnsubscribeFromEvents();
        successView.UnsubscribeFromEvents();
        repeatOperationButton.clicked -= RepeatOperationButtonClicked;
        backToMainMenuButton.clicked -= BackToMainMenuButtonClicked;

        GameManager.Instance.OnGameStateChanged -= OnGameStateChanged;
    }

    public override void ResetViewSelections()
    {
        looseView.ResetViewSelections();
        successView.ResetViewSelections();
    }

    private void RepeatOperationButtonClicked()
    {
        Debug.Log("[ResultScreen] Repeat operation clicked.");
        GameManager.Instance.RestartOperation();
    }

    private void BackToMainMenuButtonClicked()
    {
        Debug.Log("[ResultScreen] Back to main menu clicked.");
        ApplicationManager.SwitchToMainMenu(MainMenuScreenManager.MainMenuView.Statistics);
    }

    private void OnGameStateChanged(GameManager.GameState newState)
    {
        switch (newState)
        {
            case GameManager.GameState.OperationDone:
                RootElement.SetIsVisible(true);
                successView.RootElement.SetIsVisible(true);
                successAudio.Play();
                break;
            case GameManager.GameState.OperationFailed:
                RootElement.SetIsVisible(true);
                looseView.RootElement.SetIsVisible(true);
                looseAudio.Play();
                break;
            case GameManager.GameState.OperationOngoing:
                RootElement.SetIsVisible(false);
                successView.RootElement.SetIsVisible(false);
                looseView.RootElement.SetIsVisible(false);
                break;
        }
    }
}
