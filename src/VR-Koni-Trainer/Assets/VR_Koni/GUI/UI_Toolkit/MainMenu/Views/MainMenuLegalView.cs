using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Net.Mime;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace VR_Koni.GUI.UI_Toolkit.MainMenu.Views
{
  public class MainMenuLegalView : IMainMenuView
  {

      private ScrollView licenseScrollView;
      
      private readonly string[] fileNames = {"LICENSE.txt","license.txt", "license.md", "LICENSE.md"};
      
      public LocalizedString ViewName => new LocalizedString { TableReference =  ProjectConstants.UiToolKitLocalizationTableName, TableEntryReference = "MainMenuLegalViewName" };
      public VisualElement RootElement { get; private set; }

      public void SetupVisualElements(VisualElement rootElement)
      {
          RootElement = rootElement;
          
          licenseScrollView = rootElement.Q<ScrollView>("licenseScrollView");
          
          FindLicenses();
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

      public void ResetViewSelections()
      {
      
      }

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
          if (clickedButton != null)
          {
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
      }

      private void FindLicenses()
      {
          string apkPath = Application.dataPath;
          
          foreach (string filename  in fileNames)
          {
              string[] licenseFilePaths = Directory.GetFiles(apkPath, filename, SearchOption.AllDirectories);

              foreach (string path in licenseFilePaths)
              { 
                  
                  string packageName  = Path.GetFileName(Path.GetDirectoryName(path));
                  string licenseText = File.ReadAllText(path);
                  
                  CreateVisual(packageName, licenseText);
              }
          }
      }
  }  
}


