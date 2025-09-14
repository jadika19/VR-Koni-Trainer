using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views
{
    [Serializable]
    public class LicenseData
    {
        public string packageName;
        public string licenseText;
    };

    [Serializable]
    public class LicenseDataList
    {
        public List<LicenseData> licenses;
    }

    public class MainMenuLegalView : IMainMenuView
    {
        private ScrollView licenseScrollView;
        
        public LocalizedString ViewName => new LocalizedString
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuLegalViewName"
        };

        public VisualElement RootElement { get; private set; }

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;

            licenseScrollView = rootElement.Q<ScrollView>("licenseScrollView");

            LoadLicenseJson();
        }

        public void SubscribeToEvents()
        {
            List<Button> allButtons = licenseScrollView.Query<Button>().ToList();

            foreach (Button button in allButtons)
            {
                button.RegisterCallback<ClickEvent>(SwitchLicenseViability);
            }
        }

        public void UnsubscribeFromEvents()
        {
            List<Button> allButtons = licenseScrollView.Query<Button>().ToList();

            foreach (Button button in allButtons)
            {
                button.UnregisterCallback<ClickEvent>(SwitchLicenseViability);
            }
        }

        public void ResetViewSelections() {}

        private void CreateVisual(string packageName, string licenseText)
        {
            VisualElement licenseElement = new VisualElement();

            VisualElement licenseHeadElement = new VisualElement();
            licenseHeadElement.name = "LicenseHeadElement";

            Label packageNameLabel = new Label(packageName);
            packageNameLabel.AddToClassList("heading");

            Button showLicenseButton = new Button();
            showLicenseButton.AddToClassList("iconButtonLayout");
            showLicenseButton.AddToClassList("iconMore");


            Label licenseTextLabel = new Label(licenseText);
            licenseTextLabel.name = "LicenseTextLabel";
            licenseTextLabel.AddToClassList("hidden");


            licenseHeadElement.Add(packageNameLabel);
            licenseHeadElement.Add(showLicenseButton);

            licenseElement.Add(licenseHeadElement);
            licenseElement.Add(licenseTextLabel);

            licenseScrollView.Add(licenseElement);
        }

        private void SwitchLicenseViability(ClickEvent evt)
        {
            Button clickedButton = evt.target as Button;
            
            if (clickedButton == null) return;
            
            Label licenseTextLabel = clickedButton.parent.parent.Q<Label>("LicenseTextLabel");
            if (licenseTextLabel.ClassListContains("hidden"))
            {
                licenseTextLabel.RemoveFromClassList("hidden");

                clickedButton.RemoveFromClassList("iconMore");
                clickedButton.AddToClassList("iconClose");
            }
            else
            {
                licenseTextLabel.AddToClassList("hidden");

                clickedButton.RemoveFromClassList("iconClose");
                clickedButton.AddToClassList("iconMore");
            }
        }
        

        private void LoadLicenseJson()
        {
            TextAsset licenseJson = Resources.Load<TextAsset>("Json/license");
            if (licenseJson != null)
            {
                LicenseDataList licensesList = JsonUtility.FromJson<LicenseDataList>(licenseJson.text);
                foreach (var license in licensesList.licenses)
                {
                    CreateVisual(license.packageName, license.licenseText);
                }
            }
            else
            {
                Debug.LogWarning("License JSON not found in Resources/Json folder.");
            }
        }
    }
}

