using UnityEngine;
using VR_Koni.Core.Services;

namespace VR_Koni.Services
{
    public class OperationFlowService : IOperationFlowService
    {
        private readonly GameManager gameManager;
        private readonly INavigationService navigationService;

        public OperationFlowService(
            GameManager gameManager,
            INavigationService navigationService)
        {
            this.gameManager = gameManager;
            this.navigationService = navigationService;
        }

        public void RepeatOperation()
        {
            Debug.Log("[OperationFlowService] Repeat operation requested.");
            gameManager.RestartOperation();
            navigationService.NavigateToOperation();
        }

        public void LeaveToMainMenu(MainMenuTarget target)
        {
            Debug.Log($"[OperationFlowService] Leave operation room to MainMenu/{target} requested.");
            navigationService.NavigateToMainMenu(target);
        }

        public void LeaveToLogin()
        {
            Debug.Log("[OperationFlowService] Leave operation room to Login requested.");
            navigationService.NavigateToLogin();
        }
    }
}
