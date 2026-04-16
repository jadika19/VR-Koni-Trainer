using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using VContainer.Unity;
using VR_Koni.Features.Authentication;
using VR_Koni.Features.PatientSelection;
using VR_Koni.UI.MainMenu.Settings;
using VR_Koni.UI.Views.LoginRegister.Scripts;
using VR_Koni.UI.Views.MainMenu.Scripts;

namespace VR_Koni.Scopes
{
    public class ConsultationRoomScope : LifetimeScope
    {
        [SerializeField] private UIDocument loginDoc;
        [SerializeField] private UIDocument mainMenuDoc;
        [SerializeField] private LoginRegisterScreenManager loginRegisterScreenManager;
        [SerializeField] private MainMenuScreenManager mainMenuScreenManager;

        protected override void Configure(IContainerBuilder builder)
        {
            // MonoBehaviour components — VContainer injects into them
            builder.RegisterComponent(loginRegisterScreenManager);
            builder.RegisterComponent(mainMenuScreenManager);

            // ViewModels (no deps)
            builder.Register<LoginViewModel>(Lifetime.Scoped);
            builder.Register<RegisterViewModel>(Lifetime.Scoped);

            // Presenters (inject service + viewmodel)
            builder.Register<LoginPresenter>(Lifetime.Scoped);
            builder.Register<RegisterPresenter>(Lifetime.Scoped);
            builder.Register<DsgvoPresenter>(Lifetime.Scoped);
            builder.Register<PatientSelectionPresenter>(Lifetime.Scoped);
            builder.Register<SettingsPresenter>(Lifetime.Scoped);

            // EntryPoint: UIDocuments disambiguated by parameter name
            builder.RegisterEntryPoint<ConsultationRoomEntryPoint>()
                   .WithParameter("loginDoc",    loginDoc)
                   .WithParameter("mainMenuDoc", mainMenuDoc);
        }
    }
}
