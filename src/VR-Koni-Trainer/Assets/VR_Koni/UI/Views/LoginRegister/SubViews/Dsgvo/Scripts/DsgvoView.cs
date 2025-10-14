using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Helper;
using VR_Koni.UI.Views.LoginRegister.Scripts;

namespace VR_Koni.UI.Views.LoginRegister.SubViews.Dsgvo.Scripts
{
    public class DsgvoView : IUIView
    {
        public VisualElement RootElement { get; private set; }
        
        private Label goBackToRegisterScreenLabel;
        public void SetupVisualElements(VisualElement rootElement)
        {
            RootElement = rootElement;
            goBackToRegisterScreenLabel = rootElement.Q<Label>("GoBackToRegisterScreenLabel");
            ResetViewSelections();
        }

        public void SubscribeToEvents()
        {
            //Register Click event for Label
            goBackToRegisterScreenLabel.RegisterCallback<ClickEvent>(GoBackToRegisterScreen);
        }

        public void UnsubscribeFromEvents()
        {
            //Unregister Click event for label
            goBackToRegisterScreenLabel.UnregisterCallback<ClickEvent>(GoBackToRegisterScreen);
        }

        public void ResetViewSelections()
        {
            
        }
        
        /// Handles the event to go back to the Register Screen.
        private static void GoBackToRegisterScreen(ClickEvent evt)
        {
            LoginRegisterScreenManager.PrivacyPolicyIsOpen?.Invoke(false);
        }
    }
    
}
