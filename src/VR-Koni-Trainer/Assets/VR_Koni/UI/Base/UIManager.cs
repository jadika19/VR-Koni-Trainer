using UnityEngine;
using UnityEngine.UIElements;

namespace VR_Koni.UI.Base
{
    [RequireComponent(typeof(UIDocument))]
    public abstract class UIManager : MonoBehaviour, IUIView
    {
        public VisualElement RootElement { get; private set; }

        private UIDocument uiDoc;

        private void OnEnable()
        {
            uiDoc = GetComponent<UIDocument>();
            RootElement = uiDoc.rootVisualElement;
            SetupVisualElements(RootElement);
            SubscribeToEvents();
        }

        private void OnDisable() => UnsubscribeFromEvents();

        /// <summary>
        /// Called by UIPanelSettingsSwitcher after a panelSettings change causes UIDocument
        /// to rebuild its visual tree. Re-queries all elements and re-subscribes to events.
        /// </summary>
        public void Reinitialize()
        {
            if (!isActiveAndEnabled) return;
            UnsubscribeFromEvents();
            RootElement = uiDoc.rootVisualElement;
            if (RootElement == null) return;
            SetupVisualElements(RootElement);
            SubscribeToEvents();
            OnReinitialized();
        }

        /// <summary>
        /// Called after Reinitialize() completes. Override to restore view state
        /// (e.g. re-show the active sub-view) after a panel rebuild.
        /// </summary>
        protected virtual void OnReinitialized() { }

        public abstract void SetupVisualElements(VisualElement rootElement);
        public abstract void SubscribeToEvents();
        public abstract void UnsubscribeFromEvents();
        public abstract void ResetViewSelections();
    }
}
