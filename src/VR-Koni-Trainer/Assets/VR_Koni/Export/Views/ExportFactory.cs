using System.Threading.Tasks;
using VR_Koni.Export.Services;
using VR_Koni.Export.ViewModels;
using VR_Koni.UI.Views.MainMenu.SubViews.Admin.Scripts;
using VR_Koni.UserData;

namespace VR_Koni.Export.Views
{
    /// <summary>
    /// Manual dependency wiring for the Export feature.
    /// 
    /// This factory exists because vContainer is not yet in the project.
    /// When vContainer is introduced, replace this with ExportLifetimeScope:
    /// 
    ///   builder.Register&lt;IExcelExportService, ExcelExportService&gt;(Lifetime.Transient)
    ///       .WithParameter&lt;Func&lt;List&lt;Surgery&gt;&gt;&gt;(
    ///           () => DataManager.Instance.GetAllSurgeriesExceptAdmin());
    ///   builder.Register&lt;IUploadOrchestrator, UploadOrchestrator&gt;(Lifetime.Transient);
    ///   builder.Register&lt;ExportViewModel&gt;(Lifetime.Singleton);
    ///   builder.Register&lt;ExportFlowController&gt;(Lifetime.Singleton);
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
        public static ExportFlowController Create()
        {
            var exportService = new ExcelExportService(
                () => DataManager.Instance.GetAllSurgeriesExceptAdmin());

            var uploadManager = new UploadManager();

            var uploadOrchestrator = new UploadOrchestrator(
                exportService,
                uploadManager,
                () => DataManager.dbPath,
                () => DataManager.surgeryDataPath,
                () => DataManager.Instance.PrepareForUpload());

            var viewModel = new ExportViewModel();

            return new ExportFlowController(
                exportService,
                uploadOrchestrator,
                viewModel);
        }
    }
}
