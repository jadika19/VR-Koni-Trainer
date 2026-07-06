using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using VContainer.Unity;
using VR_Koni.Core;
using VR_Koni.Core.Services;
using VR_Koni.Infrastructure;
using VR_Koni.Features.DataTransfer;
using VR_Koni.Features.DataTransfer.Data.Export;
using VR_Koni.Features.DataTransfer.Data.Import;
using VR_Koni.Features.DataTransfer.Data.Upload;
using VR_Koni.Features.DataTransfer.Providers.Nextcloud;
using VR_Koni.GUI;
using VR_Koni.Infrastructure.Services;
using VR_Koni.UI.Auth;
using VR_Koni.UI.MainMenu;
using VR_Koni.UI.MainMenu.Statistics;
using VR_Koni.UI.MainMenu.Settings;
using VR_Koni.UI.MainMenu.ReviewSources;
using VR_Koni.UI.Views.MainMenu.SubViews.Admin.SubViews.NextcloudImport.Scripts;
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
            builder.RegisterBuildCallback(container =>
            {
                var switchers = GetComponentsInChildren<UIPanelSettingsSwitcher>(true);
                foreach (var switcher in switchers)
                {
                    container.Inject(switcher);
                }
            });

            // ViewModels (no deps)
            builder.Register<LoginState>(Lifetime.Scoped);
            builder.Register<RegisterState>(Lifetime.Scoped);

            // Presenters (inject service + viewmodel)
            builder.Register<LoginPresenter>(Lifetime.Scoped);
            builder.Register<RegisterPresenter>(Lifetime.Scoped);
            builder.Register<DsgvoPresenter>(Lifetime.Scoped);
            builder.Register<PatientSelectionPresenter>(Lifetime.Scoped);
            builder.Register<SettingsPresenter>(Lifetime.Scoped);
            builder.Register<StatisticsPresenter>(Lifetime.Scoped);
            builder.Register<ReviewDataSourceSelectorPresenter>(Lifetime.Scoped);
            builder.Register<NextcloudImportPresenter>(Lifetime.Scoped);

            // Export feature
            builder.Register<IExcelExportService, ExcelExportService>(Lifetime.Transient);
            builder.Register<UploadManager>(Lifetime.Transient);
            builder.Register<IUploadOrchestrator, UploadOrchestrator>(Lifetime.Transient)
                   .WithParameter("dbPath", AppPaths.DBPath)
                   .WithParameter("surgeryDataPath", AppPaths.SurgeryDataPath);
            builder.Register<ExportState>(Lifetime.Scoped);
            builder.Register<IFolderPicker, SimpleFileBrowserFolderPicker>(Lifetime.Scoped);
            builder.Register<ExportPresenter>(Lifetime.Scoped);

            // Import feature
            builder.Register<PackageExtractor>(Lifetime.Transient);
            builder.Register<IImportOrchestrator, ReviewPackageImportOrchestrator>(Lifetime.Transient)
                   .WithParameter("reviewSourcesRoot", AppPaths.ReviewSourcesRoot);
            builder.Register<NextcloudPublicShareDownloadProvider>(Lifetime.Transient);
            builder.Register<INextcloudReviewImportService, NextcloudReviewImportService>(Lifetime.Transient);

            // EntryPoint: UIDocuments disambiguated by parameter name
            builder.RegisterEntryPoint<ConsultationRoomEntryPoint>()
                   .WithParameter("loginDoc",    loginDoc)
                   .WithParameter("mainMenuDoc", mainMenuDoc);
        }
    }
}
