using VContainer;
using VR_Koni.OnBoarding;

namespace VR_Koni.OperationRoom.RadialMenu.Actions
{
    public class ToggleAffordanceCalls : RadialMenuAction
    {
        private OnBoardingManager onBoardingManager;

        [Inject]
        public void Construct(OnBoardingManager onBoardingManager)
        {
            this.onBoardingManager = onBoardingManager;
        }

        public override void Execute()
        {
            onBoardingManager?.ToggleAllCallouts();
        }
    }
}
