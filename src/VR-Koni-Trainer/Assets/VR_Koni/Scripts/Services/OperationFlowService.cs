using UnityEngine;
using VR_Koni.Core.Services;
using VR_Koni.OnBoarding;
using VR_Koni.OperationRoom;

namespace VR_Koni.Services
{
    public class OperationFlowService : IOperationFlowService
    {
        private readonly GameManager gameManager;
        private readonly INavigationService navigationService;
        private readonly OnBoardingManager onBoardingManager;
        private readonly RadialMenuTrigger radialMenuTrigger;
        private readonly SmokeExhaustSound smokeExhaustSound;

        public OperationFlowService(
            GameManager gameManager,
            INavigationService navigationService,
            OnBoardingManager onBoardingManager,
            RadialMenuTrigger radialMenuTrigger,
            SmokeExhaustSound smokeExhaustSound)
        {
            this.gameManager = gameManager;
            this.navigationService = navigationService;
            this.onBoardingManager = onBoardingManager;
            this.radialMenuTrigger = radialMenuTrigger;
            this.smokeExhaustSound = smokeExhaustSound;
        }

        public void RepeatOperation(OperationFlowContext context = OperationFlowContext.Unknown)
        {
            Debug.Log($"[OperationFlowService] Repeat operation requested. Context: {context}.");
            PrepareForOperationExit(context);
            gameManager.RestartOperation();
            navigationService.NavigateToOperation();
        }

        public void LeaveToMainMenu(
            MainMenuTarget target,
            OperationFlowContext context = OperationFlowContext.Unknown)
        {
            Debug.Log($"[OperationFlowService] Leave operation room to MainMenu/{target} requested. Context: {context}.");
            PrepareForOperationExit(context);
            navigationService.NavigateToMainMenu(target);
        }

        public void LeaveToLogin(OperationFlowContext context = OperationFlowContext.Unknown)
        {
            Debug.Log($"[OperationFlowService] Leave operation room to Login requested. Context: {context}.");
            PrepareForOperationExit(context);
            navigationService.NavigateToLogin();
        }

        private void PrepareForOperationExit(OperationFlowContext context)
        {
            Debug.Log($"[OperationFlowService] Preparing operation room for exit. Context: {context}.");
            radialMenuTrigger.PrepareForOperationExit();
            smokeExhaustSound.PrepareForOperationExit();
            onBoardingManager.PrepareForOperationExit();
        }
    }
}
