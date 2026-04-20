using VContainer;
using VR_Koni.Core.Services;

namespace VR_Koni.OperationRoom.RadialMenu.Actions
{
    public class SwitchToMainMenu : RadialMenuAction
    {
        private INavigationService navigationService;

        [Inject]
        public void Construct(INavigationService navigationService)
        {
            this.navigationService = navigationService;
        }

        public override void Execute()
        {
            navigationService.NavigateToMainMenu(MainMenuTarget.Home);
        }
    }
}
