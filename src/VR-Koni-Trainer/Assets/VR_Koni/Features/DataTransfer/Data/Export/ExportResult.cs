namespace VR_Koni.Features.DataTransfer.Data.Export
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
        public bool Success { get; private set; }
        public string FilePath { get; private set; }
        public string ErrorMessage { get; private set; }
        public string ErrorMessageKey { get; private set; }
        public string ErrorDetailMessage { get; private set; }

        public bool IsCancelled => !Success && ErrorMessage == null && ErrorMessageKey == null;

        public static ExportResult Ok(string filePath) =>
            new() { Success = true, FilePath = filePath };

        public static ExportResult Fail(string error) =>
            new() { Success = false, ErrorMessage = error };

        public static ExportResult FailWithKey(string errorMessageKey, string detailMessage = null) =>
            new()
            {
                Success = false,
                ErrorMessageKey = errorMessageKey,
                ErrorDetailMessage = detailMessage,
                ErrorMessage = detailMessage ?? errorMessageKey
            };

        public static ExportResult Cancel() =>
            new() { Success = false, ErrorMessage = null };
    }
}
