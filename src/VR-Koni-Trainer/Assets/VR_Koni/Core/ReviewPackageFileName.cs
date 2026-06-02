using System;
using System.Globalization;
using System.Text;

namespace VR_Koni.Core
{
    /// <summary>
    /// Builds and parses the uploaded review-package file name so the listing flow can derive the
    /// originating device id and upload time directly from the remote file name, without downloading
    /// and opening the manifest first.
    ///
    /// Convention: &lt;DeviceId&gt;_&lt;yyyy-MM-ddTHH-mm-ss&gt;.zip (timestamp in UTC).
    ///
    /// The device id is sanitized so it cannot contain the '_' separator or characters that are
    /// unsafe in file names; parsing therefore splits on the last '_'. Legacy archives that do not
    /// follow this convention simply fail <see cref="TryParse"/>; callers then fall back to the
    /// remote last-modified time and an empty device id.
    /// </summary>
    public static class ReviewPackageFileName
    {
        private const string EXTENSION = ".zip";
        private const string TIMESTAMP_FORMAT = "yyyy-MM-ddTHH-mm-ss";

        /// <summary>
        /// Builds the remote file name for the given device id and upload time (converted to UTC).
        /// </summary>
        public static string Build(string deviceId, DateTime uploadedAt)
        {
            string sanitizedDeviceId = SanitizeDeviceId(deviceId);
            string timestamp = uploadedAt.ToUniversalTime().ToString(TIMESTAMP_FORMAT, CultureInfo.InvariantCulture);
            return $"{sanitizedDeviceId}_{timestamp}{EXTENSION}";
        }

        /// <summary>
        /// Attempts to parse a remote file name following the convention.
        /// Returns false for names that do not match; <paramref name="deviceId"/> is then empty and
        /// <paramref name="uploadedAt"/> is default.
        /// </summary>
        public static bool TryParse(string fileName, out string deviceId, out DateTime uploadedAt)
        {
            deviceId = "";
            uploadedAt = default;

            if (string.IsNullOrEmpty(fileName))
                return false;

            if (!fileName.EndsWith(EXTENSION, StringComparison.OrdinalIgnoreCase))
                return false;

            string stem = fileName.Substring(0, fileName.Length - EXTENSION.Length);
            int separatorIndex = stem.LastIndexOf('_');
            if (separatorIndex <= 0 || separatorIndex >= stem.Length - 1)
                return false;

            string devicePart = stem.Substring(0, separatorIndex);
            string timestampPart = stem.Substring(separatorIndex + 1);

            if (!DateTime.TryParseExact(
                    timestampPart,
                    TIMESTAMP_FORMAT,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out DateTime parsed))
            {
                return false;
            }

            deviceId = devicePart;
            uploadedAt = parsed;
            return true;
        }

        /// <summary>
        /// Returns a file-system-safe device id (only [A-Za-z0-9-], other characters replaced with
        /// '-'). Shared by the upload file-name convention and the downloaded review-source folder name.
        /// </summary>
        public static string SanitizeDeviceId(string deviceId)
        {
            if (string.IsNullOrEmpty(deviceId))
                return "unknown-device";

            StringBuilder builder = new(deviceId.Length);
            foreach (char c in deviceId)
            {
                bool isAllowed = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-';
                builder.Append(isAllowed ? c : '-');
            }

            return builder.Length == 0 ? "unknown-device" : builder.ToString();
        }
    }
}
