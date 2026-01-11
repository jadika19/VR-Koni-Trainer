using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.SDF.Raymarching.Scripts;
using VR_Koni.UI.Common.Scripts.Components.Charts;
using VR_Koni.UI.Common.Scripts.Helper;
using VR_Koni.UserData;
using ImageGallery = VR_Koni.UI.Common.Scripts.Components.Gallery.ImageGallery;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Details.SubViews.DetailsDetails.Scripts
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

        private Surgery surgery;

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
            this.surgery = surgery;
            
            detailsDetailsLletzValueLabel.text = surgery.LLETZ.ToString();
            detailsDetailsMaxDepthValueLabel.text = surgery.MaxDepthInMM.ToString("F1") + " mm";
            detailsDetailContactValueLabel.text = surgery.ContactTimeInSeconds.ToString("F2") + " s";
            detailsDetailsVolumeValueLabel.text = surgery.VolumeInMM.ToString("F2") + " mm³";

            string failureReason = surgery.GetFailureReasons();
            detailDetailsFailureReasonContainer.style.display = failureReason != "" ? DisplayStyle.Flex : DisplayStyle.None;
            detailsDetailsFailureReasonDescriptionLabel.style.color = ChartColors.Orange;
            detailsDetailsFailureReasonValueLabel.style.color = ChartColors.Orange;
            detailsDetailsFailureReasonValueLabel.text = failureReason;

            imageGallery.FolderPath = surgery.GetImagePath();

            GameObject rayMarchingVolume = GameObject.Find("RayMarchingVolume");
            SDFTextureGenerator generator = rayMarchingVolume.GetComponent<SDFTextureGenerator>();

            ISDFShape slingShape = new SDFShapes.SlingParams(
                                                             radius: 0.01225f,
                                                             xScale: 0.8f,
                                                             boxHeight: 0.0019f,
                                                             extrusionHeight: 0.0005f
                                                            );

            RayMarchHelper helper = rayMarchingVolume.GetComponent<RayMarchHelper>();
            if (helper == null || helper.object1 == null)
            {
                Debug.LogError("RayMarchHelper or targetObject missing on RayMarchingVolume.");
                return;
            }
                     
            generator.SetSDFDataRebased(
                surgery.frameData,
                slingShape,
                helper.object1,
                surgery.KoniPosition,
                surgery.KoniRotation,
                surgery.KoniScale
            );
        }
    }
}
