using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Common.SubViews.Depth.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Common.SubViews.Deviation.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Common.SubViews.Velocity.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Details.SubViews.DetailsDetails.Scripts;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Core.UI;
using VR_Koni.Domain;
using VR_Koni.UI.Base;

namespace VR_Koni.UI.Views.MainMenu.SubViews.Statistics.SubViews.Details.Scripts
{
    public class MainMenuStatisticsSurgeryDetailsSubView : IMainMenuView
    {
        public LocalizedString ViewName => new LocalizedString();
        public VisualElement RootElement { get; private set; }
        
        private IUIView[] allSubViews;
        
        private readonly MainMenuStatisticsSurgeryDetailsDetailsSubView detailsSubView = new();
        private readonly MainMenuStatisticsDepthSubView depthSubView = new();
        private readonly MainMenuStatisticsVelocitySubView velocitySubView = new();
        private readonly MainMenuStatisticsDeviationSubView deviationSubView = new();
        
        private Button lastSelectedStatisticsSubViewButton;
        private Button detailsDetailsButton;
        private Button detailsDepthButton;
        private Button detailsVelocityButton;
        private Button detailsDeviationButton;

        private Surgery surgery;
        
        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            allSubViews = new IUIView[]
            {
                detailsSubView, depthSubView, velocitySubView, deviationSubView
            };
            
            detailsSubView.SetupVisualElements(rootElement.Q("MainMenuStatisticsSurgeryDetailsDetailsSubView"));
            depthSubView.SetupVisualElements(rootElement.Q("MainMenuStatisticsDepthSubView"));
            velocitySubView.SetupVisualElements(rootElement.Q("MainMenuStatisticsVelocitySubView"));
            deviationSubView.SetupVisualElements(rootElement.Q("MainMenuStatisticsDeviationSubView"));
            
            detailsDetailsButton = rootElement.Q<Button>("DetailsDetailsButton");
            detailsDepthButton = rootElement.Q<Button>("DetailsDepthButton");
            detailsVelocityButton = rootElement.Q<Button>("DetailsVelocityButton");
            detailsDeviationButton = rootElement.Q<Button>("DetailsDeviationButton");
            
            SwitchToView(null, detailsSubView);
        }

        public void SetupVisualElements(VisualElement rootElement, IPatientRepository patientRepository)
        {
            SetupVisualElements(rootElement);
            detailsSubView.SetPatientRepository(patientRepository);
        }

        public void SetReviewServices(
            IReviewPatientSettingsRepository reviewPatientSettings,
            IReviewAssetPathResolver assetPathResolver)
        {
            detailsSubView.SetReviewServices(reviewPatientSettings, assetPathResolver);
        }

        public void SubscribeToEvents()
        {
            detailsDetailsButton.RegisterCallback<ClickEvent, IUIView>(SwitchToView, detailsSubView);
            detailsDepthButton.RegisterCallback<ClickEvent, IUIView>(SwitchToView, depthSubView);
            detailsVelocityButton.RegisterCallback<ClickEvent, IUIView>(SwitchToView, velocitySubView);
            detailsDeviationButton.RegisterCallback<ClickEvent, IUIView>(SwitchToView, deviationSubView);
            
            foreach (IUIView view in allSubViews)
            {
                view.SubscribeToEvents();
            }
        }

        public void UnsubscribeFromEvents()
        {
            detailsDetailsButton.UnregisterCallback<ClickEvent, IUIView>(SwitchToView);
            detailsDepthButton.UnregisterCallback<ClickEvent, IUIView>(SwitchToView);
            detailsVelocityButton.UnregisterCallback<ClickEvent, IUIView>(SwitchToView);
            detailsDeviationButton.UnregisterCallback<ClickEvent, IUIView>(SwitchToView);
            
            foreach (IUIView view in allSubViews)
            {
                view.UnsubscribeFromEvents();
            }
        }

        public void ResetViewSelections()
        {
            foreach (IUIView view in allSubViews)
            {
                view.ResetViewSelections();
            }
        }
        
        private void SwitchToView(ClickEvent _, IUIView selectedView)
        {
            foreach (IUIView view in allSubViews)
            {
                view.RootElement.SetIsVisible(false);
            }
            
            selectedView.RootElement.SetIsVisible(true);
            
            AddClassToSelectedButton(
                                     selectedView == detailsSubView ? detailsDetailsButton :
                                     selectedView == depthSubView ? detailsDepthButton :
                                     selectedView == velocitySubView ?  detailsVelocityButton:
                                     selectedView == deviationSubView ?  detailsDeviationButton:
                                     null
                                    );
        }
        
        private void AddClassToSelectedButton(Button selectedButton)
        {
            lastSelectedStatisticsSubViewButton?.RemoveFromClassList("selected");
            selectedButton?.AddToClassList("selected");
            lastSelectedStatisticsSubViewButton = selectedButton;
        }

        public void DisplaySelectedSurgery(Surgery surgeryPara)
        {
            surgery = surgeryPara;
            
            detailsSubView.DisplaySurgeryDetails(surgery);
            detailsSubView.ShowDetails(surgery.PatientId, surgery.ReferenceDepthMin, surgery.ReferenceDepthMax);

            depthSubView.DisplaySelectedSurgery(surgery);
            deviationSubView.DisplaySelectedSurgery(surgery);
            velocitySubView.DisplaySelectedSurgery(surgery);
        }
    }
}
