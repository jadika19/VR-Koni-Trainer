using System;
using UnityEngine.UIElements;
using VR_Koni.UI.Views.LoginRegister.SubViews.Dsgvo.Scripts;

namespace VR_Koni.Features.Authentication
{
    public class DsgvoPresenter : IDisposable
    {
        private DsgvoView view;
        private EventCallback<ClickEvent> onGoBackClicked;

        public void Bind(DsgvoView parameterView, Action onBack)
        {
            view     = parameterView;
            onGoBackClicked = _ => onBack?.Invoke();
            view.GoBackLabel.RegisterCallback(onGoBackClicked);
        }

        public void Dispose()
        {
            if (view?.GoBackLabel != null)
                view.GoBackLabel.UnregisterCallback(onGoBackClicked);
            view = null;
            onGoBackClicked = null;
        }
    }
}
