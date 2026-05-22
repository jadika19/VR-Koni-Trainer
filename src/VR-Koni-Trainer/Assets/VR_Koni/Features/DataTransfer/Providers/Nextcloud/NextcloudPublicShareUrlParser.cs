using System;

namespace VR_Koni.Features.DataTransfer.Providers.Nextcloud
{
    /// <summary>
    /// Pure parser for Nextcloud public-share URLs.
    /// It extracts the share token, validates supported schemes, and computes the WebDAV base URL.
    /// </summary>
    public static class NextcloudPublicShareUrlParser
    {
        /// <summary>
        /// Parses a user-entered public-share URL into an immutable value used by transport and UI validation.
        /// The method never throws for invalid user input; validation failures are represented in the returned value.
        /// </summary>
        public static ParsedNextcloudUrl Parse(string shareUrl)
        {
            if (string.IsNullOrWhiteSpace(shareUrl))
                return ParsedNextcloudUrl.Invalid(NextcloudPublicShareUrlValidationStatus.Empty);

            string trimmedUrl = shareUrl.Trim();
            if (!Uri.TryCreate(trimmedUrl, UriKind.Absolute, out Uri uri))
                return ParsedNextcloudUrl.Invalid(NextcloudPublicShareUrlValidationStatus.InvalidFormat);

            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                return ParsedNextcloudUrl.Invalid(NextcloudPublicShareUrlValidationStatus.InvalidScheme);

            string shareToken = ExtractShareToken(uri);
            if (string.IsNullOrWhiteSpace(shareToken))
                return ParsedNextcloudUrl.Invalid(NextcloudPublicShareUrlValidationStatus.InvalidFormat);

            return ParsedNextcloudUrl.Valid(trimmedUrl, shareToken, GetBaseUrl(uri));
        }

        private static string ExtractShareToken(Uri uri)
        {
            string path = uri.AbsolutePath.TrimEnd('/');

            int sIndex = path.LastIndexOf("/s/", StringComparison.Ordinal);
            if (sIndex >= 0)
                return path[(sIndex + 3)..];

            int lastSlash = path.LastIndexOf('/');
            return lastSlash >= 0 ? path[(lastSlash + 1)..] : null;
        }

        private static string GetBaseUrl(Uri uri)
        {
            string baseUrl = $"{uri.Scheme}://{uri.Host}";
            if (!uri.IsDefaultPort)
                baseUrl += $":{uri.Port}";

            return baseUrl;
        }
    }
}
