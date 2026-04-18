using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using VR_Koni;
using VR_Koni.Audio;
using VR_Koni.Core.Services;
using VR_Koni.Core.UI;
using VR_Koni.Features.Operation;
using VR_Koni.UI.Base;

public class ResultScreenManager : UIManager, IResultView
{
    private const string Trace = "[VRKONI_FLOW]";

    protected override bool RequiresExplicitInitialize => true;

    public VisualElement rootElement { get; private set; }
    private Button repeatOperationButton;
    private Button backToMainMenuButton;

    private readonly LooseView looseView = new();
    private readonly SuccessView successView = new();
    
    [Header("Audio")]
    [SerializeField] private AudioSource successAudio;
    [SerializeField] private AudioSource looseAudio;

    private ResultPresenter resultPresenter;
    private GameManager gameManager;
    private INavigationService navigationService;
    private GameManager.GameState lastState = GameManager.GameState.OperationOngoing;

    [Inject]
    public void Construct(
        ResultPresenter resultPresenter,
        GameManager gameManager,
        INavigationService navigationService)
    {
        this.resultPresenter = resultPresenter;
        this.gameManager = gameManager;
        this.navigationService = navigationService;
    }
    
    public override void SetupVisualElements(VisualElement rootElement)
    {
        Debug.Log($"{Trace} ResultScreen.SetupVisualElements rootNull={rootElement == null}");
        this.rootElement = rootElement;
        looseView.SetupVisualElements(rootElement.Q("LooseView"));
        successView.SetupVisualElements(rootElement.Q("SuccessView"));
        repeatOperationButton = rootElement.Q<Button>("RepeatOperationButton");
        backToMainMenuButton = rootElement.Q<Button>("MainMenuButton");
        Debug.Log($"{Trace} ResultScreen.SetupVisualElements repeat={repeatOperationButton != null} mainMenu={backToMainMenuButton != null}");
    }

    public override void SubscribeToEvents()
    {
        Debug.Log($"{Trace} ResultScreen.SubscribeToEvents rootHash={RootElement?.GetHashCode() ?? 0} state={gameManager.CurrentState}");
        looseView.SubscribeToEvents();
        successView.SubscribeToEvents();
        repeatOperationButton.clicked += RepeatOperationButtonClicked;
        backToMainMenuButton.clicked += BackToMainMenuButtonClicked;

        gameManager.OnGameStateChanged += OnGameStateChanged;
        resultPresenter.Bind(this);
        ApplyGameState(gameManager.CurrentState);
    }

    public override void UnsubscribeFromEvents()
    {
        Debug.Log($"{Trace} ResultScreen.UnsubscribeFromEvents rootHash={RootElement?.GetHashCode() ?? 0}");
        looseView.UnsubscribeFromEvents();
        successView.UnsubscribeFromEvents();
        repeatOperationButton.clicked -= RepeatOperationButtonClicked;
        backToMainMenuButton.clicked -= BackToMainMenuButtonClicked;

        resultPresenter.Unbind();
        gameManager.OnGameStateChanged -= OnGameStateChanged;
    }

    public override void ResetViewSelections()
    {
        looseView.ResetViewSelections();
        successView.ResetViewSelections();
    }

    private void RepeatOperationButtonClicked()
    {
        Debug.Log($"{Trace} ResultScreen.RepeatOperation clicked state={gameManager.CurrentState}");
        gameManager.RestartOperation();
    }

    private void BackToMainMenuButtonClicked()
    {
        Debug.Log($"{Trace} ResultScreen.BackToMainMenu clicked state={gameManager.CurrentState}");
        navigationService.NavigateToMainMenu(MainMenuTarget.Statistics);
    }

    public void ShowSuccess(int lletz, float maxDepth, float contactTime)
    {
        successView.ShowResults(lletz, maxDepth, contactTime);
    }

    public void ShowFailure(string description)
    {
        looseView.ShowMistake(description);
    }

    private void OnGameStateChanged(GameManager.GameState newState)
    {
        Debug.Log($"{Trace} ResultScreen.OnGameStateChanged state={newState}");
        lastState = newState;
        ApplyGameState(newState);
    }

    protected override void OnReinitialized()
    {
        Debug.Log($"{Trace} ResultScreen.OnReinitialized lastState={lastState}");
        ApplyGameState(lastState);
    }

    private void ApplyGameState(GameManager.GameState newState)
    {
        Debug.Log($"{Trace} ResultScreen.ApplyGameState state={newState} rootNull={RootElement == null}");
        switch (newState)
        {
            case GameManager.GameState.OperationDone:
                RootElement.SetIsVisible(true);
                successView.RootElement.SetIsVisible(true);
                successAudio.Play();
                break;
            case GameManager.GameState.OperationFailed:
            case GameManager.GameState.OperationFailedWithCutout:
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
