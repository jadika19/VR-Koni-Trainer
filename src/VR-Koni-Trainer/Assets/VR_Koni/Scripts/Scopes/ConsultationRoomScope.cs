using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using VContainer.Unity;
using VR_Koni.Features.Authentication;
using VR_Koni.UI.Views.LoginRegister.Scripts;

namespace VR_Koni.Scopes
{
    public class ConsultationRoomScope : LifetimeScope
    {
        [SerializeField] private UIDocument loginDoc;
        [SerializeField] private UIDocument mainMenuDoc;
        [SerializeField] private LoginRegisterScreenManager loginRegisterScreenManager;

        protected override void Configure(IContainerBuilder builder)
        {
            // MonoBehaviour component — VContainer injects into it
            builder.RegisterComponent(loginRegisterScreenManager);

            // ViewModels (no deps)
            builder.Register<LoginViewModel>(Lifetime.Scoped);
            builder.Register<RegisterViewModel>(Lifetime.Scoped);

            // Presenters (inject service + viewmodel)
            builder.Register<LoginPresenter>(Lifetime.Scoped);
            builder.Register<RegisterPresenter>(Lifetime.Scoped);
            builder.Register<DsgvoPresenter>(Lifetime.Scoped);

            // EntryPoint: UIDocuments disambiguated by parameter name
            builder.RegisterEntryPoint<ConsultationRoomEntryPoint>()
                   .WithParameter("loginDoc",    loginDoc)
                   .WithParameter("mainMenuDoc", mainMenuDoc);
        }
    }
}
