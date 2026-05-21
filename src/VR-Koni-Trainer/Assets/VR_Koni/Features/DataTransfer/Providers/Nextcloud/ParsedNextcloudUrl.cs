namespace VR_Koni.Features.DataTransfer.Providers.Nextcloud
{
    public enum NextcloudPublicShareUrlValidationStatus
    {
        Empty,
        InvalidFormat,
        InvalidScheme,
        Valid
    }

    public readonly struct ParsedNextcloudUrl
    {
        public bool IsValid { get; }
        public NextcloudPublicShareUrlValidationStatus ValidationStatus { get; }
        public string ShareUrl { get; }
        public string ShareToken { get; }
        public string WebDavBaseUrl { get; }

        private ParsedNextcloudUrl(
            bool isValid,
            NextcloudPublicShareUrlValidationStatus validationStatus,
            string shareUrl,
            string shareToken,
            string webDavBaseUrl)
        {
            IsValid = isValid;
            ValidationStatus = validationStatus;
            ShareUrl = shareUrl;
            ShareToken = shareToken;
            WebDavBaseUrl = webDavBaseUrl;
        }

        public static ParsedNextcloudUrl Valid(string shareUrl, string shareToken, string webDavBaseUrl) =>
            new(true, NextcloudPublicShareUrlValidationStatus.Valid, shareUrl, shareToken, webDavBaseUrl);

        public static ParsedNextcloudUrl Invalid(NextcloudPublicShareUrlValidationStatus validationStatus) =>
            new(false, validationStatus, null, null, null);
    }
}
