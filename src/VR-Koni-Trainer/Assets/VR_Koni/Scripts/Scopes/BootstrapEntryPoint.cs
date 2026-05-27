using VContainer.Unity;
using VR_Koni.Core.Services;

namespace VR_Koni.Scopes
{
    /// <summary>
    /// Initial entry point for the application, triggered once the RootLifetimeScope is built.
    /// It ensures the transition from the persistent Bootstrap scene to the initial application scene.
    /// </summary>
    public sealed class BootstrapEntryPoint : IInitializable
    {
        private readonly INavigationService navigationService;

        public BootstrapEntryPoint(INavigationService navigationService)
        {
            this.navigationService = navigationService;
        }

        public void Initialize()
        {
            // Trigger transition to the initial login/consultation room state.
            navigationService.NavigateToLogin(NavigationContext.Bootstrap);
        }
    }
}
