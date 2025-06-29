using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.GUI.UI_Toolkit.Components.Charts;
using VR_Koni.GUI.UI_Toolkit.Components.Gallery;
using VR_Koni.GUI.UI_Toolkit.Helper;
using VR_Koni.UserData;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views.StatisticsViews.StatisticsSubViews
{
    public class MainMenuStatisticsSurgeryDetailsDetailsSubView : IUIView
    {
        public LocalizedString ViewName => new LocalizedString();
        
        private Button outcomeButton;

        private Label detailsDetailsLletzValueLabel;
        private Label detailsDetailsMaxDepthValueLabel;
        private Label detailsDetailContactValueLabel;
        private Label detailsDetailsVolumeValueLabel;
        private VisualElement detailDetailsFailureReasonContainer;
        private Label detailsDetailsFailureReasonDescriptionLabel;
        private Label detailsDetailsFailureReasonValueLabel;
        private ImageGallery imageGallery;

        public VisualElement RootElement { get; private set; }

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            
            detailsDetailsLletzValueLabel = rootElement.Q<Label>("DetailsDetailsLletzValueLabel");
            detailsDetailsMaxDepthValueLabel = rootElement.Q<Label>("DetailsDetailsMaxDepthValueLabel");
            detailsDetailContactValueLabel = rootElement.Q<Label>("DetailsDetailContactValueLabel");
            detailsDetailsVolumeValueLabel = rootElement.Q<Label>("DetailsDetailsVolumeValueLabel");
            detailDetailsFailureReasonContainer = rootElement.Q<VisualElement>("DetailsDetailsFailureReasonContainer");
            detailsDetailsFailureReasonDescriptionLabel = rootElement.Q<Label>("DetailsDetailsFailureReasonDescriptionLabel");
            detailsDetailsFailureReasonValueLabel = rootElement.Q<Label>("DetailsDetailsFailureReasonValueLabel");
            imageGallery = rootElement.Q<ImageGallery>("ImageGallery");
        }

        public void SubscribeToEvents()
        {
            
        }

        public void UnsubscribeFromEvents()
        {
            
        }

        public void ResetViewSelections()
        {
            
        }

        public void DisplaySurgeryDetails(Surgery surgery)
        {
            if (surgery == null) return;
            detailsDetailsLletzValueLabel.text = surgery.LLETZ.ToString();
            detailsDetailsMaxDepthValueLabel.text = surgery.MaxDepthInMM.ToString("F2") + " mm";
            detailsDetailContactValueLabel.text = surgery.ContactTimeInSeconds.ToString("F2") + " s";
            detailsDetailsVolumeValueLabel.text = surgery.VolumeInMM.ToString("F2") + " mm³";

            string failureReason = surgery.GetFailureReasons();
            detailDetailsFailureReasonContainer.style.display = failureReason != "" ? DisplayStyle.Flex : DisplayStyle.None;
            detailsDetailsFailureReasonDescriptionLabel.style.color = ChartColors.Orange;
            detailsDetailsFailureReasonValueLabel.style.color = ChartColors.Orange;
            detailsDetailsFailureReasonValueLabel.text = failureReason;

            imageGallery.FolderPath = surgery.GetImagePath();
        }
    }
}
