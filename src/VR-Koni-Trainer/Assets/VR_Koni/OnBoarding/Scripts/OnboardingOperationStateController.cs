using System;
using VContainer.Unity;

namespace VR_Koni.OnBoarding
{
    public class OnboardingOperationStateController : IStartable, IDisposable
    {
        private readonly GameManager gameManager;
        private readonly OnBoardingManager onBoardingManager;

        public OnboardingOperationStateController(
            GameManager gameManager,
            OnBoardingManager onBoardingManager)
        {
            this.gameManager = gameManager;
            this.onBoardingManager = onBoardingManager;
        }

        public void Start()
        {
            gameManager.OnGameStateChanged += HandleGameStateChanged;
        }

        public void Dispose()
        {
            gameManager.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void HandleGameStateChanged(GameManager.GameState newState)
        {
            switch (newState)
            {
                case GameManager.GameState.OperationDone:
                    onBoardingManager.ContinueAfterOperationSuccess();
                    break;
                case GameManager.GameState.OperationFailed:
                case GameManager.GameState.OperationFailedWithCutout:
                    onBoardingManager.HideForOperationResult();
                    break;
                case GameManager.GameState.OperationOngoing:
                    onBoardingManager.ShowForOperationOngoing();
                    break;
            }
        }
    }
}
