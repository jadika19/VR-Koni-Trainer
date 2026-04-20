namespace VR_Koni.Core.Services
{
    /// <summary>
    /// Coordinates operation-room exits so result UI, radial menu, onboarding, and debug flows
    /// do not each invent their own leave/repeat sequence.
    /// </summary>
    public interface IOperationFlowService
    {
        void RepeatOperation();
        void LeaveToMainMenu(MainMenuTarget target);
        void LeaveToLogin();
    }
}
