using UnityEngine.Localization;
using UnityEngine.UIElements;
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

        public VisualElement RootElement { get; private set; }

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            
            detailsDetailsLletzValueLabel = rootElement.Q<Label>("DetailsDetailsLletzValueLabel");
            detailsDetailsMaxDepthValueLabel = rootElement.Q<Label>("DetailsDetailsMaxDepthValueLabel");
            detailsDetailContactValueLabel = rootElement.Q<Label>("DetailsDetailContactValueLabel");
            detailsDetailsVolumeValueLabel = rootElement.Q<Label>("DetailsDetailsVolumeValueLabel");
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
        }
    }
}
