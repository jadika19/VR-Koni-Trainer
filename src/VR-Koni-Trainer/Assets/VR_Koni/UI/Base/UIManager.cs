using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace VR_Koni.UI.Base
{
    [RequireComponent(typeof(UIDocument))]
    public abstract class UIManager : MonoBehaviour, IUIView
    {
        public VisualElement RootElement { get; private set; }
        public event Action VisualTreeWillDetach;
        public event Action VisualTreeReady;

        private UIDocument uiDoc;
        private bool initialized;
        private bool subscribed;
        private bool hasBoundVisualTree;
        private VisualElement pendingAttachRoot;
        private VisualElement boundRoot;

        public bool IsVisualTreeReady => subscribed && IsVisualTreeCurrent();
        private bool CanBindVisualTree => isActiveAndEnabled && (!RequiresExplicitInitialize || initialized);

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

            BindCurrentVisualTree(forceRebind: false);
        }

        private void OnEnable()
        {
            if (RequiresExplicitInitialize && !initialized)
                return;

            BindCurrentVisualTree(forceRebind: false);
        }

        private void LateUpdate()
        {
            if (!CanBindVisualTree)
                return;

            if (!subscribed || !IsVisualTreeCurrent())
                BindCurrentVisualTree(forceRebind: false);
        }

        private void OnDisable()
        {
            ClearPendingAttach();
            DetachCurrentVisualTree();
            RootElement = null;
            boundRoot = null;
        }

        private bool BindCurrentVisualTree(bool forceRebind)
        {
            uiDoc ??= GetComponent<UIDocument>();

            if (!forceRebind && subscribed && IsVisualTreeCurrent())
            {
                NotifyVisualTreeReady(replayState: false);
                return true;
            }

            DetachCurrentVisualTree();

            VisualElement root = uiDoc.rootVisualElement;
            if (root == null)
                return false;

            if (root.panel == null)
            {
                WaitForAttach(root);
                return false;
            }

            RootElement = root;
            boundRoot = root;
            boundRoot.RegisterCallback<DetachFromPanelEvent>(OnBoundRootDetachedFromPanel);

            SetupVisualElements(RootElement);
            SubscribeToEvents();
            subscribed = true;
            bool replayState = hasBoundVisualTree;
            hasBoundVisualTree = true;
            NotifyVisualTreeReady(replayState);
            return true;
        }

        private void WaitForAttach(VisualElement root)
        {
            ClearPendingAttach();
            pendingAttachRoot = root;
            pendingAttachRoot.RegisterCallback<AttachToPanelEvent>(OnRootAttachedToPanel);
        }

        private void OnRootAttachedToPanel(AttachToPanelEvent _)
        {
            VisualElement attachedRoot = pendingAttachRoot;
            ClearPendingAttach();

            uiDoc ??= GetComponent<UIDocument>();
            if (!isActiveAndEnabled)
                return;

            if (ReferenceEquals(attachedRoot, uiDoc.rootVisualElement))
                BindCurrentVisualTree(forceRebind: true);
            else
                Reinitialize();
        }

        private void ClearPendingAttach()
        {
            if (pendingAttachRoot == null)
                return;

            pendingAttachRoot.UnregisterCallback<AttachToPanelEvent>(OnRootAttachedToPanel);
            pendingAttachRoot = null;
        }

        private void DetachCurrentVisualTree()
        {
            if (!subscribed)
                return;

            if (boundRoot != null)
                boundRoot.UnregisterCallback<DetachFromPanelEvent>(OnBoundRootDetachedFromPanel);

            VisualTreeWillDetach?.Invoke();
            UnsubscribeFromEvents();
            subscribed = false;
            boundRoot = null;
        }

        private void OnBoundRootDetachedFromPanel(DetachFromPanelEvent _)
        {
            VisualElement detachedRoot = RootElement;
            DetachCurrentVisualTree();

            if (!isActiveAndEnabled)
                return;

            uiDoc ??= GetComponent<UIDocument>();
            VisualElement currentRoot = uiDoc.rootVisualElement;
            if (currentRoot == null)
            {
                WaitForAttach(detachedRoot);
                return;
            }

            if (ReferenceEquals(currentRoot, detachedRoot))
                WaitForAttach(currentRoot);
            else
                Reinitialize();
        }

        private bool IsVisualTreeCurrent()
        {
            uiDoc ??= GetComponent<UIDocument>();
            return RootElement != null
                && RootElement.panel != null
                && ReferenceEquals(RootElement, uiDoc.rootVisualElement);
        }

        /// <summary>
        /// Re-queries all elements, re-subscribes to events, and replays view state for
        /// the current UIDocument tree. If the tree is not attached to a panel yet, binding
        /// resumes from AttachToPanelEvent instead of a frame delay.
        /// </summary>
        public void Reinitialize()
        {
            if (!CanBindVisualTree) return;

            BindCurrentVisualTree(forceRebind: true);
        }

        private void NotifyVisualTreeReady(bool replayState)
        {
            if (replayState)
                OnReinitialized();

            VisualTreeReady?.Invoke();
        }

        /// <summary>
        /// Called after each successful visual-tree bind. Override to restore view state
        /// (e.g. re-show the active sub-view) after activation or panel rebuild.
        /// </summary>
        protected virtual void OnReinitialized() { }

        public abstract void SetupVisualElements(VisualElement rootElement);
        public abstract void SubscribeToEvents();
        public abstract void UnsubscribeFromEvents();
        public abstract void ResetViewSelections();
    }
}
