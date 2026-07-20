using VContainer.Unity;
using VR_Koni.OnBoarding.UI.Views.OnBoardingView.Scripts;
using VR_Koni.OperationRoom;
using VR_Koni.UI.Views.HeightAdjustment.Scripts;
using VR_Koni.UI.Views.Patient.Scripts;

namespace VR_Koni.Scopes
{
    public class OperationRoomEntryPoint : IStartable
    {
        private readonly ResultScreenManager resultScreenManager;
        private readonly PatientScreenManager patientScreenManager;
        private readonly OnBoardingView onBoardingView;
        private readonly HeightAdjustment heightAdjustment;
        private readonly UserPreferenceLoader userPreferenceLoader;

        public OperationRoomEntryPoint(
            ResultScreenManager resultScreenManager,
            PatientScreenManager patientScreenManager,
            OnBoardingView onBoardingView,
            HeightAdjustment heightAdjustment,
            UserPreferenceLoader userPreferenceLoader)
        {
            this.resultScreenManager = resultScreenManager;
            this.patientScreenManager = patientScreenManager;
            this.onBoardingView = onBoardingView;
            this.heightAdjustment = heightAdjustment;
            this.userPreferenceLoader = userPreferenceLoader;
        }

        public void Start()
        {
            userPreferenceLoader.Apply();
            resultScreenManager.Initialize();
            patientScreenManager.Initialize();
            onBoardingView.Initialize();
            heightAdjustment.Initialize();
        }
    }
}
