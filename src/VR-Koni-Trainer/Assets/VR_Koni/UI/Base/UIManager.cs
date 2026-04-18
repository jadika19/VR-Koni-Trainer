using UnityEngine;
using UnityEngine.UIElements;

namespace VR_Koni.UI.Base
{
    [RequireComponent(typeof(UIDocument))]
    public abstract class UIManager : MonoBehaviour, IUIView
    {
        public VisualElement RootElement { get; private set; }

        private UIDocument uiDoc;
        private bool initialized;
        private bool subscribed;

        /// <summary>
        /// Override when dependencies must be injected before SetupVisualElements() runs.
        /// The composition root must then call Initialize() after injection/activation.
        /// </summary>
        protected virtual bool RequiresExplicitInitialize => false;

        protected virtual void Awake()
        {
            uiDoc = GetComponent<UIDocument>();
        }

        public void Initialize()
        {
            initialized = true;

            if (!isActiveAndEnabled)
                return;

            if (subscribed && IsVisualTreeCurrent())
                Reinitialize();
            else
                InitializeVisualTree();
        }

        private void OnEnable()
        {
            if (RequiresExplicitInitialize && !initialized)
                return;

            InitializeVisualTree();
        }

        private void OnDisable()
        {
            if (!subscribed) return;

            UnsubscribeFromEvents();
            subscribed = false;
        }

        private bool InitializeVisualTree()
        {
            uiDoc ??= GetComponent<UIDocument>();
            if (subscribed && IsVisualTreeCurrent())
                return true;

            if (subscribed)
            {
                UnsubscribeFromEvents();
                subscribed = false;
            }

            RootElement = uiDoc.rootVisualElement;
            if (RootElement == null) return false;

            SetupVisualElements(RootElement);
            SubscribeToEvents();
            subscribed = true;
            return true;
        }

        private bool IsVisualTreeCurrent()
        {
            uiDoc ??= GetComponent<UIDocument>();
            return RootElement != null
                && RootElement.panel != null
                && ReferenceEquals(RootElement, uiDoc.rootVisualElement);
        }

        /// <summary>
        /// Called by UIPanelSettingsSwitcher after a panelSettings change causes UIDocument
        /// to rebuild its visual tree. Re-queries all elements and re-subscribes to events.
        /// </summary>
        public void Reinitialize()
        {
            if (RequiresExplicitInitialize && !initialized) return;
            if (!isActiveAndEnabled) return;

            if (subscribed)
            {
                UnsubscribeFromEvents();
                subscribed = false;
            }

            if (InitializeVisualTree())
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
