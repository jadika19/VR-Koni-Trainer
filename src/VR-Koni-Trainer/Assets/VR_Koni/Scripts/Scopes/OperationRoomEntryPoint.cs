using VContainer.Unity;
using VR_Koni.OperationRoom;
using VR_Koni.UI.Views.HeightAdjustment.Scripts;
using VR_Koni.UI.Views.Patient.Scripts;

namespace VR_Koni.Scopes
{
    public class OperationRoomEntryPoint : IStartable
    {
        private readonly ResultScreenManager resultScreenManager;
        private readonly OnBoardingView onBoardingView;
        private readonly PatientScreenManager patientScreenManager;
        private readonly HeightAdjustment heightAdjustment;
        private readonly UserPreferenceLoader userPreferenceLoader;

        public OperationRoomEntryPoint(
            ResultScreenManager resultScreenManager,
            OnBoardingView onBoardingView,
            PatientScreenManager patientScreenManager,
            HeightAdjustment heightAdjustment,
            UserPreferenceLoader userPreferenceLoader)
        {
            this.resultScreenManager = resultScreenManager;
            this.onBoardingView = onBoardingView;
            this.patientScreenManager = patientScreenManager;
            this.heightAdjustment = heightAdjustment;
            this.userPreferenceLoader = userPreferenceLoader;
        }

        public void Start()
        {
            userPreferenceLoader.Apply();
            resultScreenManager.Initialize();
            onBoardingView.Initialize();
            patientScreenManager.Initialize();
            heightAdjustment.Initialize();
        }
    }
}
