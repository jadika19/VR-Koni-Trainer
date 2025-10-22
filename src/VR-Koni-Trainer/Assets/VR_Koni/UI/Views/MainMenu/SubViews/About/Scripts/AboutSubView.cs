using System.Collections.Generic;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.GUI;
using VR_Koni.UI.Common.Scripts.Helper;
using VR_Koni.UI.Views.MainMenu.SubViews.About.SubViews.KoniInfo.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.About.SubViews.KoniLicense.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.About.SubViews.ExternLicense.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Common.Scripts;


namespace VR_Koni.UI.Views.MainMenu.SubViews.About.Scripts
{
    public class AboutSubView : IMainMenuView
    {
        private KoniInfoSubView koniInfoSubView = new KoniInfoSubView();
        private KoniLicenseSubView koniLicenseSubView = new KoniLicenseSubView();
        private ExternLicenseSubView externLicenseSubView = new ExternLicenseSubView();
        
        private List<IUIView> allSubViews = new List<IUIView>();

        private Button[] aboutButtons;
        private Button koniInfoButton;
        private Button externalLicensButton;
        private Button koiniLicenseButton;
        private Button lastSelectedViewButton;
        
        
        public LocalizedString ViewName => new LocalizedString
        {
            TableReference = ProjectConstants.UiToolKitLocalizationTableName,
            TableEntryReference = "MainMenuAboutViewName"
        };

        public VisualElement RootElement { get; private set; }

        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            
            koniInfoSubView.SetupVisualElements(RootElement.Q("koniInfoSubView"));
            koniLicenseSubView.SetupVisualElements(RootElement.Q("koniLicenseSubView"));
            externLicenseSubView.SetupVisualElements(RootElement.Q("externalLicenseSubView"));
            
            allSubViews = new List<IUIView>()
            {
                koniInfoSubView,
                koniLicenseSubView,
                externLicenseSubView
            };
            
            koniInfoButton = RootElement.Q<Button>("koniInfoButton");
            externalLicensButton = RootElement.Q<Button>("externalLicenseButton");
            koiniLicenseButton = RootElement.Q<Button>("koniLicenseButton");

            aboutButtons = new []
            {
                koniInfoButton, externalLicensButton, koiniLicenseButton
            };
            
            SwitchToSubView(null, koniInfoSubView);
        }
        

        public void SubscribeToEvents()
        {   
            koniInfoButton.RegisterCallback<ClickEvent, IUIView>(SwitchToSubView, koniInfoSubView);
            koiniLicenseButton.RegisterCallback<ClickEvent, IUIView>(SwitchToSubView, koniLicenseSubView);
            externalLicensButton.RegisterCallback<ClickEvent, IUIView>(SwitchToSubView, externLicenseSubView);
            
            
            externLicenseSubView.SubscribeToEvents();
        }

        public void UnsubscribeFromEvents()
        {
            koniInfoButton.UnregisterCallback<ClickEvent, IUIView>(SwitchToSubView);
            koiniLicenseButton.UnregisterCallback<ClickEvent, IUIView>(SwitchToSubView);
            externalLicensButton.UnregisterCallback<ClickEvent, IUIView>(SwitchToSubView);
            
            externLicenseSubView.UnsubscribeFromEvents();
        }
        
        public void ResetViewSelections() {}
        
        
        private void SwitchToSubView(ClickEvent evt, IUIView selectedSubView)
        {
            
            foreach (IUIView subView in allSubViews)
            {
                subView.RootElement.SetIsVisible(false);
            }
            
            selectedSubView.RootElement.SetIsVisible(true);
            
            AddClassToSelectedButton(
                                     selectedSubView == koniInfoSubView ? koniInfoButton :
                                     selectedSubView == koniLicenseSubView ? koiniLicenseButton :
                                     selectedSubView == externLicenseSubView ? externalLicensButton :
                                     null
                                    );
            
            
           
        
        }
        
        private void AddClassToSelectedButton(Button selectedButton)
        {
            lastSelectedViewButton?.RemoveFromClassList("selected");
            selectedButton?.AddToClassList("selected");
            lastSelectedViewButton = selectedButton;
        }
    }
}
