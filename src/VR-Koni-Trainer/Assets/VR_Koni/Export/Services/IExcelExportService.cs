using System;
using System.Threading;
using System.Threading.Tasks;
using VR_Koni.Export.Domain;

namespace VR_Koni.Export.Services
{
    /// <summary>
    /// Generates an Excel file containing surgery data.
    /// 
    /// Implementations report progress via IProgress and support cancellation.
    /// The caller is responsible for choosing the target directory
    /// (file dialog, temp path, etc.).
    /// </summary>
    public interface IExcelExportService
    {
        /// <summary>
        /// Exports all surgery data to an Excel file in the given directory.
        /// Returns ExportResult.Ok with the exact file path on success.
        /// </summary>
        Task<ExportResult> ExportAsync(
            string targetDirectory,
            IProgress<ExportProgress> progress = null,
            CancellationToken ct = default);
    }
}
