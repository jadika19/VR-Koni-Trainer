namespace VR_Koni.Core.Services
{
    /// <summary>
    /// Coordinates operation-room exits so result UI, radial menu, onboarding, and debug flows
    /// do not each invent their own leave/repeat sequence.
    /// </summary>
    public interface IOperationFlowService
    {
        void RepeatOperation(OperationFlowContext context = OperationFlowContext.Unknown);
        void LeaveToMainMenu(MainMenuTarget target, OperationFlowContext context = OperationFlowContext.Unknown);
        void LeaveToLogin(OperationFlowContext context = OperationFlowContext.Unknown);
    }

    public enum OperationFlowContext
    {
        Unknown,
        ResultScreenRepeat,
        ResultScreenBackToMainMenu,
        RadialMenuHome,
        RadialMenuLogout,
        OnboardingSkip
    }
}
