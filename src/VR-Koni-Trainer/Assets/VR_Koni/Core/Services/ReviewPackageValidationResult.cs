namespace VR_Koni.Core.Services
{
    /// <summary>
    /// Outcome of validating an extracted review package.
    /// Carries a localization key and optional detail when invalid, so callers can surface the reason.
    /// </summary>
    public readonly struct ReviewPackageValidationResult
    {
        public bool IsValid { get; }
        public string ErrorMessageKey { get; }
        public string ErrorDetail { get; }

        private ReviewPackageValidationResult(bool isValid, string errorMessageKey, string errorDetail)
        {
            IsValid = isValid;
            ErrorMessageKey = errorMessageKey;
            ErrorDetail = errorDetail;
        }

        public static ReviewPackageValidationResult Valid() =>
            new(true, null, null);

        public static ReviewPackageValidationResult Invalid(string errorMessageKey, string errorDetail) =>
            new(false, errorMessageKey, errorDetail);
    }
}
