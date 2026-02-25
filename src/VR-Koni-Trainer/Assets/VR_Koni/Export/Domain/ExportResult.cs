namespace VR_Koni.Export.Domain
{
    /// <summary>
    /// Outcome of an export or upload operation.
    /// 
    /// Use the static factory methods for clarity:
    ///   ExportResult.Ok(filePath)
    ///   ExportResult.Fail(errorMessage)
    ///   ExportResult.Cancel()
    /// </summary>
    public class ExportResult
    {
        public bool Success { get; init; }
        public string FilePath { get; init; }
        public string ErrorMessage { get; init; }

        public bool IsCancelled => !Success && ErrorMessage == null;

        public static ExportResult Ok(string filePath) =>
            new() { Success = true, FilePath = filePath };

        public static ExportResult Fail(string error) =>
            new() { Success = false, ErrorMessage = error };

        public static ExportResult Cancel() =>
            new() { Success = false, ErrorMessage = null };
    }
}
