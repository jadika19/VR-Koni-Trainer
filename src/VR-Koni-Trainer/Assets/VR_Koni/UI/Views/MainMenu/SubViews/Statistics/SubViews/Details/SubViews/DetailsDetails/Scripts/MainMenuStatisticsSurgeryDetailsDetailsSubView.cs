using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.Core.Repositories;
using VR_Koni.SDF.Raymarching.Scripts;
using VR_Koni.UI.Common.Scripts.Components.Charts;
using VR_Koni.UI.Base;
using CutoutViewer = VR_Koni.SDF.Raymarching.Scripts.CutoutViewer;
using ImageGallery = VR_Koni.UI.Common.Scripts.Components.Gallery.ImageGallery;
using Surgery = VR_Koni.Domain.Surgery;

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

        private VisualElement imageGalleryParent;
        private VisualElement galleryGridContainer;
        private CutoutViewer cutoutViewer;

        private Surgery surgery;
        private IPatientRepository patientRepository;

        public VisualElement RootElement { get; private set; }

        public void SetPatientRepository(IPatientRepository patientRepository)
        {
            this.patientRepository = patientRepository;
        }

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
            
            imageGalleryParent = imageGallery.parent;
            galleryGridContainer = imageGalleryParent.Q<VisualElement>("GalleryGridContainer");
            cutoutViewer = imageGalleryParent.Q<CutoutViewer>("CutoutViewer");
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
            
            string failureReason = surgery.GetFailureReasons();
            
            // Clear all images in GalleryGridContainer when surgery failed
            if (failureReason != "")
            {
                if (galleryGridContainer is { childCount: > 0 }) galleryGridContainer.Clear();

                cutoutViewer.DisableButton();
            }

            detailsDetailsLletzValueLabel.text = surgery.LLETZ.ToString();
            detailsDetailsMaxDepthValueLabel.text = surgery.MaxDepthInMm.ToString("F1") + " mm";
            detailsDetailContactValueLabel.text = surgery.ContactTimeInSeconds.ToString("F2") + " s";
            detailsDetailsVolumeValueLabel.text = surgery.VolumeInMm.ToString("F2") + " mm³";
            
            detailDetailsFailureReasonContainer.style.display = failureReason != "" ? DisplayStyle.Flex : DisplayStyle.None;
            detailsDetailsFailureReasonDescriptionLabel.style.color = ChartColors.Orange;
            detailsDetailsFailureReasonValueLabel.style.color = ChartColors.Orange;
            detailsDetailsFailureReasonValueLabel.text = failureReason;

            if (failureReason == "")
            {
                cutoutViewer.EnableButton();
                imageGallery.FolderPath = surgery.GetImagePath();
            }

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
            
            Texture2D cervixTexture = patientRepository?.GetById(surgery.FindingID)?.CervixCancerTexture;
            helper.SetTexture(cervixTexture);
                     
            generator.SetSDFDataRebased(
                surgery.SurgeryFrame,
                slingShape,
                helper.object1,
                surgery.KoniPosition,
                surgery.KoniRotation,
                surgery.KoniScale
            );
        }
    }
}
