using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using VContainer.Unity;
using VR_Koni.Core;
using VR_Koni.Infrastructure;
using VR_Koni.Features.Authentication;
using VR_Koni.Features.Export;
using VR_Koni.Features.Export.Data;
using VR_Koni.Features.PatientSelection;
using VR_Koni.Infrastructure.Services;
using VR_Koni.UI.MainMenu.Statistics;
using VR_Koni.UI.MainMenu.Settings;
using VR_Koni.UI.Views.LoginRegister.Scripts;
using VR_Koni.UI.Views.MainMenu.Scripts;
using VR_Koni.UI.Views.MainMenu.SubViews.Admin.Scripts;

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
            builder.Register<StatisticsPresenter>(Lifetime.Scoped);

            // Export feature
            builder.Register<IExcelExportService, ExcelExportService>(Lifetime.Transient);
            builder.Register<UploadManager>(Lifetime.Transient);
            builder.Register<IUploadOrchestrator, UploadOrchestrator>(Lifetime.Transient)
                   .WithParameter("dbPath", AppPaths.DBPath)
                   .WithParameter("surgeryDataPath", AppPaths.SurgeryDataPath);
            builder.Register<ExportViewModel>(Lifetime.Scoped);
            builder.Register<IFolderPicker, SimpleFileBrowserFolderPicker>(Lifetime.Scoped);
            builder.Register<ExportPresenter>(Lifetime.Scoped);

            // EntryPoint: UIDocuments disambiguated by parameter name
            builder.RegisterEntryPoint<ConsultationRoomEntryPoint>()
                   .WithParameter("loginDoc",    loginDoc)
                   .WithParameter("mainMenuDoc", mainMenuDoc);
        }
    }
}
