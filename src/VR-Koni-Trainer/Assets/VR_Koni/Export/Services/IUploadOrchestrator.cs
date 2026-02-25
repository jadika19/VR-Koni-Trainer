using System;
using System.Threading;
using System.Threading.Tasks;
using VR_Koni.Export.Domain;
using VR_Koni.UI.Views.MainMenu.SubViews.Admin.Scripts;

namespace VR_Koni.Export.Services
{
    /// <summary>
    /// Orchestrates the complete upload pipeline:
    /// Excel export → collect files → ZIP → upload to provider.
    /// 
    /// Uses IExcelExportService internally for step 1,
    /// so export logic is not duplicated.
    /// </summary>
    public interface IUploadOrchestrator
    {
        /// <summary>
        /// Runs the full upload pipeline with the given provider.
        /// Reports overall progress (0–100%) across all steps.
        /// </summary>
        Task<ExportResult> UploadAsync(
            IUploadProvider provider,
            IProgress<ExportProgress> progress = null,
            CancellationToken ct = default);
    }
}
