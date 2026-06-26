using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
using VR_Koni.OperationRoom;
using VR_Koni.SDF.Raymarching.Scripts;
using VR_Koni.UI.Common.Scripts.Components.Charts;
using VR_Koni.UI.Base;
using CutoutViewer = VR_Koni.SDF.Raymarching.Scripts.CutoutViewer;
using ImageGallery = VR_Koni.UI.Common.Scripts.Components.Gallery.ImageGallery;
using Surgery = VR_Koni.Domain.Surgery;
using static VR_Koni.UI.Base.LocalizationHelper;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Details.SubViews.DetailsDetails.Scripts
{
    public class MainMenuStatisticsSurgeryDetailsDetailsSubView : IUIView
    {
        public LocalizedString ViewName => new LocalizedString();
        
        private Button outcomeButton;

        private Label detailsDetailsLletzValueLabel;
        private Label detailsDetailsMaxDepthValueLabel;
        private Label detailsDetailsReferenceRangeValueLabel;
        private Label detailsDetailContactValueLabel;
        private Label detailsDetailsVolumeValueLabel;
        private VisualElement detailDetailsFailureReasonContainer;
        private Label detailsDetailsFailureReasonDescriptionLabel;
        private VisualElement failureReasonListContainer;
        private ImageGallery imageGallery;

        // Information about the Patient
        private Label patientName;
        private Label patientAge;
        private Label patientDiagnosis;
        private Label patientChildWish;
        private VisualElement patientDiagnosisText;
        private readonly LocalizedString yesLabel = L("Admin.PatientSelection.Yes.Value", ProjectConstants.StringTableMainMenu);
        private readonly LocalizedString noLabel  = L("Admin.PatientSelection.No.Value",  ProjectConstants.StringTableMainMenu);
        private readonly LocalizedString medHistoryLabel = L("Admin.PatientSelection.MedicalHistory.Title", ProjectConstants.StringTableMainMenu);
        private readonly LocalizedString medicationLabel = L("Admin.PatientSelection.Medication.Title",     ProjectConstants.StringTableMainMenu);

        private VisualElement imageGalleryParent;
        private VisualElement galleryGridContainer;
        private CutoutViewer cutoutViewer;

        private Surgery surgery;
        private IPatientRepository patientRepository;
        private IReviewPatientSettingsRepository reviewPatientSettings;
        private IReviewAssetPathResolver assetPathResolver;

        public VisualElement RootElement { get; private set; }

        public void SetPatientRepository(IPatientRepository patientRepository)
        {
            this.patientRepository = patientRepository;
        }

        public void SetReviewServices(
            IReviewPatientSettingsRepository reviewPatientSettings,
            IReviewAssetPathResolver assetPathResolver)
        {
            this.reviewPatientSettings = reviewPatientSettings;
            this.assetPathResolver = assetPathResolver;
        }

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            
            detailsDetailsLletzValueLabel = rootElement.Q<Label>("DetailsDetailsLletzValueLabel");
            detailsDetailsMaxDepthValueLabel = rootElement.Q<Label>("DetailsDetailsMaxDepthValueLabel");
            detailsDetailsReferenceRangeValueLabel = rootElement.Q<Label>("DetailsReferenceRangeValueLabel");
            detailsDetailContactValueLabel = rootElement.Q<Label>("DetailsDetailContactValueLabel");
            detailsDetailsVolumeValueLabel = rootElement.Q<Label>("DetailsDetailsVolumeValueLabel");
            detailDetailsFailureReasonContainer = rootElement.Q<VisualElement>("DetailsDetailsFailureReasonContainer");
            detailsDetailsFailureReasonDescriptionLabel = rootElement.Q<Label>("DetailsDetailsFailureReasonDescriptionLabel");
            failureReasonListContainer = rootElement.Q<VisualElement>("DetailsDetailsFailureReasonListContainer");
            imageGallery = rootElement.Q<ImageGallery>("ImageGallery");
            
            // Information about Patient:
            patientName = rootElement.Q<Label>("PatientName");
            patientAge = rootElement.Q<Label>("PatientAge");
            patientChildWish = rootElement.Q<Label>("PatientChildWish");
            patientDiagnosis = rootElement.Q<Label>("PatientDiagnosis");
            patientDiagnosisText = rootElement.Q<VisualElement>("PatientDiagnosisText");
            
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
            
            IPatientData patientData = patientRepository.GetById(surgery.PatientId);
            PatientSettings reviewSettings = reviewPatientSettings.GetForPatient(surgery.PatientId);
            Vector2Int idealRange = patientData.IdealCuttingDepth;
            Vector2Int refRange = new Vector2Int(
                                                 reviewSettings.IdealCutDepthMin != 0 ? reviewSettings.IdealCutDepthMin : idealRange.x,
                                                 reviewSettings.IdealCutDepthMax != 0 ? reviewSettings.IdealCutDepthMax : idealRange.y);
            
            detailsDetailsLletzValueLabel.text = failureReason != "" ? "-" : surgery.LLETZ.ToString();
            detailsDetailsMaxDepthValueLabel.text = surgery.MaxDepthInMm.ToString("F1") + " mm";
            detailsDetailsReferenceRangeValueLabel.text = "(" + refRange.x + " - " + refRange.y + ")";
            detailsDetailContactValueLabel.text = surgery.ContactTimeInSeconds.ToString("F2") + " s";
            detailsDetailsVolumeValueLabel.text = surgery.VolumeInMm.ToString("F2") + " mm³";
            
            detailDetailsFailureReasonContainer.style.display = failureReason != "" ? DisplayStyle.Flex : DisplayStyle.None;
            detailsDetailsFailureReasonDescriptionLabel.style.color = ChartColors.Orange;
            PopulateFailureReasonList(surgery.GetFailureCriteriaList());

            if (failureReason == "")
            {
                cutoutViewer.EnableButton();
                imageGallery.FolderPath = assetPathResolver.GetSurgeryImageFolder(surgery);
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
            
            Texture2D cervixTexture = patientRepository?.GetById(surgery.PatientId)?.CervixCancerTexture;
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
        private void PopulateFailureReasonList(IReadOnlyList<LoseCriteria> criteria)
        {
            failureReasonListContainer.Clear();
            List<string> localizedReasons = FailureChecker.GetLoseCriteriaListAsString(criteria.ToArray());
            foreach (string reason in localizedReasons)
            {
                Label bullet = new Label("• " + reason);
                bullet.AddToClassList("failure-reason-bullet");
                bullet.style.color = ChartColors.Orange;
                failureReasonListContainer.Add(bullet);
            }
        }

        public void ShowDetails(int patientId)
        {
            IPatientData patientsData = this.patientRepository.GetById(patientId);
            patientName.text      = patientsData.Name;
            patientAge.text       = patientsData.Age.ToString();
            patientChildWish.text = patientsData.ChildWish ? yesLabel.GetLocalizedString() : noLabel.GetLocalizedString();
            patientDiagnosis.text = $"CIN {patientsData.CancerDiagnosis}";
            
            patientDiagnosisText.Clear();
            AddDescriptionBlock(medHistoryLabel.GetLocalizedString(), patientsData.Anamnese);
            AddDescriptionBlock(medicationLabel.GetLocalizedString(), patientsData.Findings);
        }


        private void AddDescriptionBlock(string title, string content)
        {
            VisualElement block = new VisualElement();
            block.AddToClassList("description-block");

            Label titleLabel = new Label(title);
            titleLabel.AddToClassList("description-title");

            Label contentLabel = new Label(content);
            contentLabel.AddToClassList("description-text");

            block.Add(titleLabel);
            block.Add(contentLabel);

            patientDiagnosisText.Add(block);
        }
    }
}


