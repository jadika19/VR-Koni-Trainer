using System;

namespace VR_Koni.Core.UI
{
    /// <summary>
    /// Abstract base for all Presenters.
    /// ScreenManager receives the Presenter via [Inject], creates the View with new(),
    /// then calls Bind(view) in SubscribeToEvents() and Unbind() in UnsubscribeFromEvents().
    /// </summary>
    public abstract class PresenterBase<TView> where TView : class
    {
        protected TView View { get; private set; }

        public void Bind(TView view)
        {
            View = view ?? throw new ArgumentNullException(nameof(view));
            OnBind();
        }

        public void Unbind()
        {
            if (View == null) return;

            OnUnbind();
            View = null;
        }

        /// <summary>Subscribe to view events and push initial state into the view.</summary>
        protected abstract void OnBind();

        /// <summary>Unsubscribe from all view events.</summary>
        protected abstract void OnUnbind();
    }
}
