using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.UI.Base;
using VR_Koni.UI.Views.MainMenu.SubViews.About.Scripts;

namespace VR_Koni.UI.Views.MainMenu.SubViews.About.SubViews.ExternLicense.Scripts
{
    public class ExternLicenseSubView : IUIView
    {
        private const string EXTERNAL_LICENSE_JSON_PATH = "Json/external_license";
        private Dictionary<string, string> licenseData = new Dictionary<string, string>();
        private Dictionary<string, Button> licenseButtons = new Dictionary<string, Button>();
        public VisualElement RootElement { get; set; }
        
        private VisualElement detailsContainer;
        private Button detailsCloseButton;
        private ScrollView detailsScrollView;
        
        
        private ScrollView externalLicenseScrollView;

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            externalLicenseScrollView = RootElement.Q<ScrollView>("externalLicenseScrollView");
            
            
            licenseData = GetLicenseData();

            licenseButtons.Clear();
            externalLicenseScrollView.Clear();

            foreach (var license in licenseData)
            {
                Button btn = new Button();
                btn.text = license.Key;
                btn.AddToClassList("button");
                licenseButtons.Add(license.Key, btn);
                externalLicenseScrollView.Add(btn);
            }
            
            detailsContainer = RootElement.Q("detailsContainer");
            detailsCloseButton = RootElement.Q<Button>("detailsCloseButton");
            detailsScrollView = RootElement.Q<ScrollView>("detailsScrollView");
            detailsContainer.SetIsVisible(false);
        }

        public void SubscribeToEvents()
        {   
            detailsCloseButton.RegisterCallback<ClickEvent>(HideDetailsContainer);
            
            
            foreach (var button in licenseButtons)
            {   
                string title = button.Key;
                Button btn = button.Value;
                btn.RegisterCallback<ClickEvent, string>(SetDetailsScrollView, title);
            }
        }

        public void UnsubscribeFromEvents()
        {
            detailsCloseButton.UnregisterCallback<ClickEvent>(HideDetailsContainer);
            
            foreach (var button in licenseButtons)
            {   
                string title = button.Key;
                Button btn = button.Value;
                btn.UnregisterCallback<ClickEvent, string>(SetDetailsScrollView);
            }
        }

        public void ResetViewSelections()
        {
           
        }
        
        private Dictionary<string, string> GetLicenseData()
        {
            LicenseDataList licensesList = LoadJsonFromResources<LicenseDataList>(EXTERNAL_LICENSE_JSON_PATH);

            Dictionary<string, string> data = new Dictionary<string, string>();
            
            if (licensesList == null)
            {
                data.Add("No External Licensees Found", "No External Licensees Found");
                return data;
            }
            
            foreach (var license in licensesList.licenses)
            {
                data[license.packageName] = license.licenseText;
            }
            
            return data;
        }
        
        private T LoadJsonFromResources<T>(string filePath) where T : class
        {
            TextAsset jsonAsset = Resources.Load<TextAsset>(filePath);
            if (jsonAsset == null)
            {
                Debug.LogWarning($"JSON file not found at {filePath}.");
                return null;
            }

            T list = JsonUtility.FromJson<T>(jsonAsset.text);
            if (list != null)
            {
                return (list);
            }

            Debug.LogWarning($"Failed to parse JSON from {filePath}.");
            return null;
        }

        private void SetDetailsScrollView(ClickEvent evt, string title)
        {
            Label titleLabel = new Label();
            titleLabel.text = title;
            titleLabel.AddToClassList("title");
            
            Label textLabel = new Label();
            textLabel.text = licenseData[title];
            textLabel.AddToClassList("long-text");
            
            detailsScrollView.Clear();
            detailsScrollView.Add(titleLabel);
            detailsScrollView.Add(textLabel);
            
            detailsContainer.SetIsVisible(true);
            externalLicenseScrollView.SetIsVisible(false);
        }

        private void HideDetailsContainer(ClickEvent evt)
        {
            detailsContainer.SetIsVisible(false);
            externalLicenseScrollView.SetIsVisible(true);
        }
    }
}
