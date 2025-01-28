using System;
using System.Globalization;
using System.Linq;
using System.Text;
using NUnit.Framework.Internal;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.UserData;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views.StatisticsViews
{
    public class MainMenuStatisticsSurgeryDetailsSubView : IMainMenuView
    {
        public LocalizedString ViewName => new LocalizedString();
        private readonly LocalizedString noSurgeryText = new LocalizedString { TableReference =  ProjectConstants.UiToolKitLocalizationTableName, TableEntryReference = "MainMenuStatisticsViewSurgeryDetailsSubViewNoSurgeryText" };

        public VisualElement RootElement { get; private set; }
        private TextElement summaryRightSide;
        private VisualElement imageFullscreen;
        private VisualElement graphFullscreen;
        private Button imageFullscreenButton;
        private Button graphFullscreenButton;

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            summaryRightSide = rootElement.Q<TextElement>("SummaryRightSide");
            imageFullscreen = rootElement.Q("CutoutImage");
            graphFullscreen = rootElement.Q("CutoutGraph");
            imageFullscreenButton = rootElement.Q<Button>("CutoutImageFullscreenButton");
            graphFullscreenButton = rootElement.Q<Button>("CutoutGraphFullscreenButton");

            if (DataManager.Instance == null)
            {
                Debug.LogError("Instance is null");
                return;
            }

            if (DataManager.Instance.CurrentUser?.Surgeries == null)
            {
                Debug.LogError("Surgeries is null");
                return;
            }

            if(DataManager.Instance.CurrentUser.Surgeries.Any())
            {
                FillSummary(DataManager.Instance.CurrentUser.Surgeries.Last());
            }
            else
            {
                summaryRightSide.text = noSurgeryText.GetLocalizedString();
            }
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
            sb.AppendLine($"<size=120%><b>{surgery.Date.ToString(CultureInfo.CurrentCulture)}</b></size>");
            sb.AppendLine(surgery.LLETZ.ToString());
            sb.AppendLine(surgery.MaxDepth.ToString("F3") + " mm");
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

        /// <summary>
        /// Updates the LAstTrySubView with the provided surgery data. 
        /// Displays surgery-specific details in the summary and updates related visuals like images and graphs.
        /// If no surgery is provided, displays a default message indicating no data is available.
        /// </summary>
        /// <param name="surgery">The surgery data to display. If null, a default message is shown.</param>
        public void DisplaySelectedSurgery(Surgery surgery)
        {
            if (surgery == null)
            {
                summaryRightSide.text = noSurgeryText.GetLocalizedString();
                imageFullscreen.style.backgroundImage = new StyleBackground((Texture2D)null);
                return;
            }

            FillSummary(surgery);

            // example image path
            const string IMAGE_PATH =
                "Assets/VR_Koni/GUI/UI_Toolkit/MainMenu/Images/Cone Image.png";

            Texture2D imageTexture = LoadImage(IMAGE_PATH);
            AddImage(imageTexture, IMAGE_PATH);

            // TODO: use this after imagePath. is available in Surgery
            //Texture2D imageTexture = LoadImage(surgery.imagePath);
            //AddImage(imageTexture, surgery.imagePath);

            // TODO: Update the graph 
        }

        /// <summary>
        /// Sets the background image for the `imageFullscreen` element. 
        /// If the provided texture is null, it clears the background and logs an error with the specified image path.
        /// </summary>
        /// <param name="imageTexture">The texture to be applied as the background image. If null, the background will be cleared.</param>
        /// <param name="imagePath">The path of the image file, used for error logging if the texture is null.</param>
        private void AddImage(Texture2D imageTexture, string imagePath)
        {
            if (imageTexture == null)
            {
                Debug.LogError($"Failed to load image at path: {imagePath}");
                // Clear background if loading fails
                imageFullscreen.style.backgroundImage = new StyleBackground((Texture2D)null);
                return;
            }

            imageFullscreen.style.backgroundImage = new StyleBackground(imageTexture);
        }
        
        /// <summary>
        /// Loads an image from the specified file path into a Texture2D object.
        /// If the path is null, empty, or the file does not exist, returns null.
        /// </summary>
        /// <param name="path">The file path of the image to load.</param>
        /// <returns>
        /// A Texture2D object containing the image data if the file is successfully loaded; 
        /// otherwise, null.
        /// </returns>
        private static Texture2D LoadImage(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogError("Image path is null or empty.");
                return null;
            }

            // Check if the file exists
            if (!System.IO.File.Exists(path))
            {
                Debug.LogError($"Image file does not exist at path: {path}");
                return null;
            }

            // Load image data
            Texture2D texture = new (2, 2);
            try
            {
                byte[] imageData = System.IO.File.ReadAllBytes(path);
                if (imageData.Length > 0)
                {
                    texture.LoadImage(imageData);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to load image from path: {path}. Exception: {ex.Message}");
                return null;
            }
            return texture;
        }
    }
}
