using VR_Koni.Features.Export;
using VR_Koni.Features.Export.Data;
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
            ExcelExportService exportService = new ExcelExportService(
                                                                      () => DataManager.Instance.GetAllSurgeriesExceptAdmin());

            UploadManager uploadManager = new UploadManager();

            UploadOrchestrator uploadOrchestrator = new UploadOrchestrator(
                                                                           exportService,
                                                                           uploadManager,
                                                                           () => DataManager.dbPath,
                                                                           () => DataManager.surgeryDataPath,
                                                                           () => DataManager.Instance.PrepareForUpload());

            ExportViewModel viewModel = new ExportViewModel();

            return new ExportPresenter(
                exportService,
                uploadOrchestrator,
                viewModel, new SimpleFileBrowserFolderPicker());
        }
    }
}
