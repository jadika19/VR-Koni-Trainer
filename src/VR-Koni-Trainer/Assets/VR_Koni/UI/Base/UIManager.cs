using UnityEngine;
using UnityEngine.UIElements;

namespace VR_Koni.UI.Base
{
    [RequireComponent(typeof(UIDocument))]
    public abstract class UIManager : MonoBehaviour, IUIView
    {
        private const string Trace = "[VRKONI_FLOW]";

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
            Debug.Log($"{Trace} {GetType().Name}.Initialize active={isActiveAndEnabled} subscribed={subscribed}");
            initialized = true;

            if (!isActiveAndEnabled)
                return;

            if (subscribed)
                Reinitialize();
            else
                InitializeVisualTree();
        }

        private void OnEnable()
        {
            Debug.Log($"{Trace} {GetType().Name}.OnEnable initialized={initialized} requiresExplicit={RequiresExplicitInitialize}");
            if (RequiresExplicitInitialize && !initialized)
                return;

            InitializeVisualTree();
        }

        private void OnDisable()
        {
            Debug.Log($"{Trace} {GetType().Name}.OnDisable subscribed={subscribed}");
            if (!subscribed) return;

            UnsubscribeFromEvents();
            subscribed = false;
        }

        private bool InitializeVisualTree()
        {
            Debug.Log($"{Trace} {GetType().Name}.InitializeVisualTree subscribed={subscribed}");
            if (subscribed) return true;

            uiDoc ??= GetComponent<UIDocument>();
            RootElement = uiDoc.rootVisualElement;
            Debug.Log($"{Trace} {GetType().Name}.InitializeVisualTree rootNull={RootElement == null} rootHash={RootElement?.GetHashCode() ?? 0}");
            if (RootElement == null) return false;

            SetupVisualElements(RootElement);
            SubscribeToEvents();
            subscribed = true;
            return true;
        }

        /// <summary>
        /// Called by UIPanelSettingsSwitcher after a panelSettings change causes UIDocument
        /// to rebuild its visual tree. Re-queries all elements and re-subscribes to events.
        /// </summary>
        public void Reinitialize()
        {
            Debug.Log($"{Trace} {GetType().Name}.Reinitialize active={isActiveAndEnabled} initialized={initialized} subscribed={subscribed}");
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
