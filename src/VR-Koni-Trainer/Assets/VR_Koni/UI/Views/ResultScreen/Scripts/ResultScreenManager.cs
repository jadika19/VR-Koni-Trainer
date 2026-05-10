using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using VR_Koni;
using VR_Koni.Audio;
using VR_Koni.Core.Services;
using VR_Koni.Core.UI;
using VR_Koni.UI.Base;
using VR_Koni.UI.Operation;

public class ResultScreenManager : UIManager, IResultView
{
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
    private IOperationFlowService operationFlowService;
    private IPlatformService platformService;
    private GameManager.GameState lastState = GameManager.GameState.OperationOngoing;

    [Inject]
    public void Construct(
        ResultPresenter resultPresenter,
        GameManager gameManager,
        IOperationFlowService operationFlowService,
        IPlatformService platformService)
    {
        this.resultPresenter = resultPresenter;
        this.gameManager = gameManager;
        this.operationFlowService = operationFlowService;
        this.platformService = platformService;
    }

    public override void SetupVisualElements(VisualElement rootElement)
    {
        this.rootElement = rootElement;
        looseView.SetupVisualElements(rootElement.Q("LooseView"));
        successView.SetupVisualElements(rootElement.Q("SuccessView"));
        repeatOperationButton = rootElement.Q<Button>("RepeatOperationButton");
        backToMainMenuButton = rootElement.Q<Button>("MainMenuButton");

        PlatformScreenBackground.Apply(rootElement, platformService);
    }

    public override void SubscribeToEvents()
    {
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
        Debug.Log("[ResultScreen] Repeat operation clicked.");
        operationFlowService.RepeatOperation(OperationFlowContext.ResultScreenRepeat);
    }

    private void BackToMainMenuButtonClicked()
    {
        Debug.Log("[ResultScreen] Back to main menu clicked.");
        operationFlowService.LeaveToMainMenu(
            MainMenuTarget.Statistics,
            OperationFlowContext.ResultScreenBackToMainMenu);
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
        lastState = newState;
        ApplyGameState(newState);
    }

    protected override void OnReinitialized()
    {
        ApplyGameState(lastState);
    }

    private void ApplyGameState(GameManager.GameState newState)
    {
        if (RootElement == null || successView.RootElement == null || looseView.RootElement == null)
            return;

        RootElement.SetIsVisible(false);
        successView.RootElement.SetIsVisible(false);
        looseView.RootElement.SetIsVisible(false);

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
                break;
        }
    }
}
