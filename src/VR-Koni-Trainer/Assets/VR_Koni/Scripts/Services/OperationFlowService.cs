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

        public OperationFlowService(
            GameManager gameManager,
            INavigationService navigationService)
        {
            this.gameManager = gameManager;
            this.navigationService = navigationService;
        }

        public void RepeatOperation(OperationFlowContext context = OperationFlowContext.Unknown)
        {
            Debug.Log($"[OperationFlowService] Repeat operation requested. Context: {context}.");
            PrepareForOperationExit(context);
            gameManager.RestartOperation();
            navigationService.NavigateToOperation(ToNavigationContext(context));
        }

        public void LeaveToMainMenu(
            MainMenuTarget target,
            OperationFlowContext context = OperationFlowContext.Unknown)
        {
            Debug.Log($"[OperationFlowService] Leave operation room to MainMenu/{target} requested. Context: {context}.");
            PrepareForOperationExit(context);
            navigationService.NavigateToMainMenu(target, ToNavigationContext(context));
        }

        public void LeaveToLogin(OperationFlowContext context = OperationFlowContext.Unknown)
        {
            Debug.Log($"[OperationFlowService] Leave operation room to Login requested. Context: {context}.");
            PrepareForOperationExit(context);
            navigationService.NavigateToLogin(ToNavigationContext(context));
        }

        private void PrepareForOperationExit(OperationFlowContext context)
        {
            Debug.Log($"[OperationFlowService] Preparing operation room for exit. Context: {context}.");

            foreach (RadialMenuTrigger radialMenuTrigger in Object.FindObjectsByType<RadialMenuTrigger>(FindObjectsSortMode.None))
            {
                radialMenuTrigger.PrepareForOperationExit();
            }


            foreach (SmokeExhaustSound smokeExhaustSound in Object.FindObjectsByType<SmokeExhaustSound>(FindObjectsSortMode.None))
            {
                smokeExhaustSound.PrepareForOperationExit();
            }


            foreach (OnBoardingManager onBoardingManager in Object.FindObjectsByType<OnBoardingManager>(FindObjectsSortMode.None))
            {
                onBoardingManager.PrepareForOperationExit();
            }
                
        }

        private static NavigationContext ToNavigationContext(OperationFlowContext context)
        {
            return context switch
            {
                OperationFlowContext.ResultScreenRepeat => NavigationContext.RepeatOperation,
                OperationFlowContext.ResultScreenBackToMainMenu => NavigationContext.ResultScreenBackToMainMenu,
                OperationFlowContext.RadialMenuHome => NavigationContext.RadialMenuHome,
                OperationFlowContext.RadialMenuLogout => NavigationContext.RadialMenuLogout,
                OperationFlowContext.OnboardingSkip => NavigationContext.MainMenuStartOperation,
                _ => NavigationContext.Unknown
            };
        }
    }
}
