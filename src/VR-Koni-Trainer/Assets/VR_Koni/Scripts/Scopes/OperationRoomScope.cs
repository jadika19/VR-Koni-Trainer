using VContainer;
using VContainer.Unity;
using UnityEngine;
using VR_Koni.Core.Services;
using VR_Koni.CancerScreenshot;
using VR_Koni.Magnifier;
using VR_Koni.OnBoarding;
using VR_Koni.OperationRoom;
using VR_Koni.OperationRoom.RadialMenu.Actions;
using VR_Koni.Services;
using VR_Koni.SDF.Raymarching.Scripts;
using VR_Koni.UI.Operation;
using VR_Koni.UI.Views.Patient.Scripts;
using VR_Koni.UI.Views.HeightAdjustment.Scripts;
#if UNITY_EDITOR
using VR_Koni.Debugging;
#endif

namespace VR_Koni.Scopes
{
    public class OperationRoomScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            builder.Register<ResultPresenter>(Lifetime.Scoped);
            builder.Register<PatientScreenPresenter>(Lifetime.Scoped);
            builder.Register<IOperationFlowService, OperationFlowService>(Lifetime.Scoped);
            builder.RegisterEntryPoint<OnboardingOperationStateController>();

            builder.RegisterComponentInHierarchy<GameManager>();
            builder.RegisterComponentInHierarchy<OnBoardingManager>();
            builder.RegisterComponentInHierarchy<OnBoardingView>();
            builder.RegisterComponentInHierarchy<ResultScreenManager>();
            builder.RegisterComponentInHierarchy<HeightAdjustment>();
            builder.RegisterComponentInHierarchy<FailureChecker>();
            builder.RegisterComponentInHierarchy<PatientScreenManager>();
            builder.RegisterComponentInHierarchy<UserPreferenceLoader>();

            builder.RegisterBuildCallback(resolver =>
            {
                InjectAllInScene<OnboardingScreenMover>(resolver);
                InjectAllInScene<SwitchToLoginRegister>(resolver);
                InjectAllInScene<SwitchToMainMenu>(resolver);
                InjectAllInScene<ToggleAffordanceCalls>(resolver);
                InjectAllInScene<SDFSling>(resolver);
                InjectAllInScene<SDFTextureGenerator>(resolver);
                InjectAllInScene<HapticFeedback>(resolver);
                InjectAllInScene<OnBoardingNarrator>(resolver);
                InjectAllInScene<SmokeExhaustSound>(resolver);
                InjectAllInScene<TeleportPlayer>(resolver);
                InjectAllInScene<HeadTriggerDetection>(resolver);
                InjectAllInScene<ObjectScreenshot>(resolver);
                InjectAllInScene<HandednessHandler>(resolver);
                InjectAllInScene<HandednessHandlerSpline>(resolver);
                InjectAllInScene<SwapInputActions>(resolver);
                InjectAllInScene<RadialMenuTrigger>(resolver);
                InjectAllInScene<ZoomAdjustment>(resolver);
                InjectAllInScene<RayMarchHelper>(resolver);
#if UNITY_EDITOR
                InjectAllInScene<DebugManager>(resolver);
#endif
            });

            builder.RegisterEntryPoint<OperationRoomEntryPoint>();
        }

        private static void InjectAllInScene<T>(IObjectResolver resolver) where T : Component
        {
            foreach (T component in FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                resolver.Inject(component);
            }
        }
    }
}
