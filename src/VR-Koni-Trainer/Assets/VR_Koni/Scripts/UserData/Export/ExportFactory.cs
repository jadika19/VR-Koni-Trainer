using System;
using System.Threading.Tasks;
using VR_Koni.Core.Repositories;
using VR_Koni.Core.Services;
using VR_Koni.Domain;
using VR_Koni.Features.Export;
using VR_Koni.Features.Export.Data;
using VR_Koni.Infrastructure.Database;
using VR_Koni.Infrastructure.Database.Repositories;
using VR_Koni.Infrastructure.Services;
using VR_Koni.UI.Views.MainMenu.SubViews.Admin.Scripts;

namespace VR_Koni.UserData.Export
{
    /// <summary>
    /// Manual dependency wiring for the Export feature.
    /// 
    /// This factory exists because vContainer is not yet in the project.
    /// When vContainer is introduced, replace this with ExportLifetimeScope:
    /// 
    ///   builder.Register<IExcelExportService, ExcelExportService>(Lifetime.Transient)
    ///       .WithParameter<Func<List<Surgery>>>(
    ///           () => DataManager.Instance.GetAllSurgeriesExceptAdmin());
    ///   builder.Register<IUploadOrchestrator, UploadOrchestrator>(Lifetime.Transient);
    ///   builder.Register<ExportViewModel>(Lifetime.Singleton);
    ///   builder.Register<ExportFlowController>(Lifetime.Singleton);
    /// 
    /// Then delete this file.
    /// </summary>
    public static class ExportFactory
    {
        /// <summary>
        /// Creates a fully wired ExportFlowController with all dependencies.
        /// 
        /// Call from MainMenuAdminView.SetupVisualElements():
        ///   exportFlow = ExportFactory.Create();
        /// </summary>
        public static ExportPresenter Create()
        {
            _ = DataManager.Instance;

            DatabaseConnection db = new DatabaseConnection(DataManager.DBPath);
            ISurgeryRepository surgeryRepository = new SqliteSurgeryRepository(db);
            IDatabaseService databaseService = new DatabaseService();
            ISessionService sessionService = new DataManagerSessionService();

            ExcelExportService exportService = new ExcelExportService(surgeryRepository);

            UploadManager uploadManager = new UploadManager();

            UploadOrchestrator uploadOrchestrator = new UploadOrchestrator(
                                                                           exportService,
                                                                           uploadManager,
                                                                           DataManager.DBPath,
                                                                           DataManager.SurgeryDataPath,
                                                                           databaseService);

            ExportViewModel viewModel = new ExportViewModel();

            return new ExportPresenter(
                exportService,
                uploadOrchestrator,
                viewModel,
                new SimpleFileBrowserFolderPicker(),
                sessionService);
        }

        private sealed class DataManagerSessionService : ISessionService
        {
            public event Action<User> OnLoggedIn;
            public event Action OnLoggedOut;

            public User CurrentUser => DataManager.Instance.CurrentUser;
            public bool IsLoggedIn => CurrentUser != null;

            public Task<LoginResult> LoginAsync(string username, string password)
            {
                if (!IsLoggedIn)
                    return Task.FromResult(LoginResult.Fail("UnsupportedLegacyLogin"));

                OnLoggedIn?.Invoke(CurrentUser);
                return Task.FromResult(LoginResult.Ok(CurrentUser));
            }

            public void Logout()
            {
                DataManager.Instance.LogOutCurrentUser();
                OnLoggedOut?.Invoke();
            }
        }
    }
}
