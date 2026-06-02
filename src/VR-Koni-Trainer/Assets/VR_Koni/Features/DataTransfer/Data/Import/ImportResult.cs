using VR_Koni.Domain;

namespace VR_Koni.Features.DataTransfer.Data.Import
{
    /// <summary>
    /// Outcome of a review-package import operation.
    /// On success, carries the ReviewDataSource describing the imported package.
    ///
    /// Use the static factory methods for clarity:
    ///   ImportResult.Ok(source)
    ///   ImportResult.Fail(errorMessage)
    ///   ImportResult.FailWithKey(key, detail)
    ///   ImportResult.Cancel()
    /// </summary>
    public class ImportResult
    {
        public bool Success { get; private set; }
        public ReviewDataSource Source { get; private set; }
        public string ErrorMessage { get; private set; }
        public string ErrorMessageKey { get; private set; }
        public string ErrorDetailMessage { get; private set; }

        public bool IsCancelled => !Success && ErrorMessage == null && ErrorMessageKey == null;

        public static ImportResult Ok(ReviewDataSource source) =>
            new() { Success = true, Source = source };

        public static ImportResult Fail(string error) =>
            new() { Success = false, ErrorMessage = error };

        public static ImportResult FailWithKey(string errorMessageKey, string detailMessage = null) =>
            new()
            {
                Success = false,
                ErrorMessageKey = errorMessageKey,
                ErrorDetailMessage = detailMessage,
                ErrorMessage = detailMessage ?? errorMessageKey
            };

        public static ImportResult Cancel() =>
            new() { Success = false, ErrorMessage = null };
    }
}
