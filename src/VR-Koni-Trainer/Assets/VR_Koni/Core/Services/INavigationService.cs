namespace VR_Koni.Core.Services
{
    /// <summary>
    /// Defines scene transition operations and holds a pending MainMenu tab target.
    /// </summary>
    public interface INavigationService
    {
        /// <summary>Pending tab target for the next MainMenu load. Consumed once on read (null afterwards).</summary>
        MainMenuTarget? PendingMainMenuTarget { get; }

        /// <summary>Pending login target for the next ConsultationRoom load. Consumed once on read.</summary>
        bool ConsumePendingLogin();

        /// <summary>Loads the ConsultationRoom scene and shows the login screen.</summary>
        void NavigateToLogin(NavigationContext context = NavigationContext.Unknown);

        /// <summary>Loads the ConsultationRoom scene and opens the specified tab directly.</summary>
        void NavigateToMainMenu(
            MainMenuTarget target,
            NavigationContext context = NavigationContext.Unknown);

        /// <summary>Loads the operation scenes (MainScene + OperationRoom additive).</summary>
        void NavigateToOperation(NavigationContext context = NavigationContext.Unknown);

    }

    public enum MainMenuTarget { Home, Statistics, Guide, Settings, Tutorials, Admin, About }

    public enum NavigationContext
    {
        Unknown,
        Bootstrap,
        MainMenuStartOperation,
        MainMenuStartOperationWithOnboarding,
        MainMenuContinueOnboarding,
        RepeatOperation,
        ResultScreenBackToMainMenu,
        RadialMenuHome,
        RadialMenuLogout
    }
}
