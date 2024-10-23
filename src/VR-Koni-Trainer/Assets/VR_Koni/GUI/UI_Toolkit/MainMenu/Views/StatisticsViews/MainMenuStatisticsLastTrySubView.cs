using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine.UIElements;
using VR_Koni.UserData;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views.StatisticsViews
{
    public class MainMenuStatisticsLastTrySubView : IMainMenuView
    {
        public string ViewName => string.Empty;
        public VisualElement RootElement { get; private set; }
        private TextElement summaryRightSide;
        private VisualElement imageFullscreen, graphFullscreen;
        private Button imageFullscreenButton, graphFullscreenButton;

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            summaryRightSide = rootElement.Q<TextElement>("SummaryRightSide");
            imageFullscreen = rootElement.Q("CutoutImage");
            graphFullscreen = rootElement.Q("CutoutGraph");
            imageFullscreenButton = rootElement.Q<Button>("CutoutImageFullscreenButton");
            graphFullscreenButton = rootElement.Q<Button>("CutoutGraphFullscreenButton");

            if (DataManager.Instance != null &&
                DataManager.Instance.CurrentUser?.Surgeries != null &&
                DataManager.Instance.CurrentUser.Surgeries.Any())
                FillSummary(DataManager.Instance.CurrentUser.Surgeries.Last());
            else
                summaryRightSide.text = "Es existiert kein Versuch der hier\ndargestellt werden könnte.";
        }

        public void SubscribeToEvents()
        {
            imageFullscreenButton.RegisterCallback<ClickEvent, VisualElement>(OpenImageFullscreen, imageFullscreen);
            graphFullscreenButton.RegisterCallback<ClickEvent, VisualElement>(OpenImageFullscreen, graphFullscreen);
        }

        public void UnsubscribeFromEvents()
        {
            imageFullscreenButton.UnregisterCallback<ClickEvent, VisualElement>(OpenImageFullscreen);
            graphFullscreenButton.UnregisterCallback<ClickEvent, VisualElement>(OpenImageFullscreen);
        }

        public void ResetViewSelections() {}

        private void FillSummary(Surgery surgery)
        {
            StringBuilder sb = new();
            sb.AppendLine(surgery.Date.ToString(CultureInfo.CurrentCulture));
            sb.AppendLine(surgery.LLETZ.ToString());
            sb.AppendLine(surgery.MaxDepth.ToString("F3") + " mm");
            sb.AppendLine($"{surgery.NumOfCuts}");
            sb.AppendLine(surgery.ContactTime.ToString("F3") + " s");
            sb.AppendLine(surgery.Volume.ToString("F3") + " mm³");
            sb.AppendLine(surgery.OperationTime.ToString("F3") + " s"); //TODO: not correct time
            summaryRightSide.text = sb.ToString();
        }

        private void OpenImageFullscreen(ClickEvent evt, VisualElement imageNode)
        {
            StyleBackground image = imageNode.style.backgroundImage;
            //TODO: Display image in full scale
        }
    }
}
