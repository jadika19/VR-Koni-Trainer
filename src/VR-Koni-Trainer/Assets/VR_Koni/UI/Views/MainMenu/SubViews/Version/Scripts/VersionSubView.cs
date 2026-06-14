using System.Collections.Generic;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.Core.UI;
using VR_Koni.GUI;
using VR_Koni.UI.Base;
using VR_Koni.UI.Common.Scripts.Components.Gallery;
using VR_Koni.UI.Views.MainMenu.SubViews.About.SubViews.KoniInfo.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.About.SubViews.KoniLicense.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.About.SubViews.ExternLicense.Scripts;


namespace VR_Koni.UI.Views.MainMenu.SubViews.About.Scripts
{
    public class VersionSubView : IMainMenuView
    {
        private KoniInfoSubView koniInfoSubView = new KoniInfoSubView();
        private KoniLicenseSubView koniLicenseSubView = new KoniLicenseSubView();
        private ExternLicenseSubView externLicenseSubView = new ExternLicenseSubView();
        
        private List<IUIView> allSubViews = new List<IUIView>();
        
        public LocalizedString ViewName => new LocalizedString
        {
            TableReference = ProjectConstants.StringTableMainMenu,
            TableEntryReference = "Version.View.Title"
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
            
            SwitchToSubView(null, koniInfoSubView);
        }
        

        public void SubscribeToEvents()
        {   
            koniInfoSubView.SubscribeToEvents();
            externLicenseSubView.SubscribeToEvents();
        }

        public void UnsubscribeFromEvents()
        {
            koniInfoSubView.UnsubscribeFromEvents();
            externLicenseSubView.UnsubscribeFromEvents();
        }
        
        public void ResetViewSelections() {}
        
        
        private void SwitchToSubView(ClickEvent evt, IUIView selectedSubView)
        {
            foreach (IUIView subView in allSubViews)
            {
                subView.RootElement.SetIsVisible(true);
            }
        }
    }
}
