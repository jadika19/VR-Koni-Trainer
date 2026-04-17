using VContainer;
using VContainer.Unity;
using VR_Koni.Features.Operation;
using VR_Koni.Magnifier;
using VR_Koni.OnBoarding;
using VR_Koni.OperationRoom;
using VR_Koni.OperationRoom.RadialMenu.Actions;
using VR_Koni.UI.Views.Patient.Scripts;
using VR_Koni.UI.Views.HeightAdjustment.Scripts;

namespace VR_Koni.Scopes
{
    public class OperationRoomScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            builder.Register<ResultPresenter>(Lifetime.Scoped);
            builder.Register<PatientScreenPresenter>(Lifetime.Scoped);

            builder.RegisterComponentInHierarchy<GameManager>();
            builder.RegisterComponentInHierarchy<OnBoardingManager>();
            builder.RegisterComponentInHierarchy<OnBoardingView>();
            builder.RegisterComponentInHierarchy<ResultScreenManager>();
            builder.RegisterComponentInHierarchy<HeightAdjustment>();
            builder.RegisterComponentInHierarchy<FailureChecker>();
            builder.RegisterComponentInHierarchy<PatientScreenManager>();
            builder.RegisterComponentInHierarchy<UserPreferenceLoader>();
            builder.RegisterComponentInHierarchy<OnboardingScreenMover>();
            builder.RegisterComponentInHierarchy<HeadTriggerDetection>();
            builder.RegisterComponentInHierarchy<ToggleAffordanceCalls>();

            builder.RegisterEntryPoint<OperationRoomEntryPoint>();
        }
    }
}
