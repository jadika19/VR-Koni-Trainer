using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace VR_Koni.Features.DataTransfer.Providers.Nextcloud
{
    /// <summary>
    /// UI-free Nextcloud public-share WebDAV client.
    /// Owns public-share authentication, request headers, URL construction, and file transfer calls.
    /// Upload providers and future download/list workflows should reuse this client instead of duplicating WebDAV logic.
    /// </summary>
    public class NextcloudPublicShareClient
    {
        private const string USER_AGENT = "VR-Koni-Trainer/1.0";
        private static readonly TimeSpan timeout = TimeSpan.FromMinutes(10);

        /// <summary>
        /// Uploads a local file into the configured public share using WebDAV PUT.
        /// The parsed URL supplies the share token and WebDAV base URL; callers supply the local path and remote filename.
        /// </summary>
        public static async Task<NextcloudPublicShareUploadResult> UploadAsync(
            ParsedNextcloudUrl url,
            string localFilePath,
            string remoteFileName,
            IProgress<float> progress,
            CancellationToken ct = default)
        {
            if (!url.IsValid)
                return NextcloudPublicShareUploadResult.Failed(0, "Invalid parsed URL", 0);

            using HttpClient httpClient = CreateHttpClient(url);
            string uploadUrl = GetWebDavFileUrl(url, remoteFileName);

            Debug.Log($"Uploading to: {uploadUrl}");

            byte[] fileData = await File.ReadAllBytesAsync(localFilePath, ct);

            using ProgressableStreamContent content = new(fileData, progress);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/zip");

            HttpResponseMessage response = await httpClient.PutAsync(uploadUrl, content, ct);
            progress?.Report(1.0f);

            if (response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Created)
                return NextcloudPublicShareUploadResult.Successful();

            string responseBody = await response.Content.ReadAsStringAsync();
            return NextcloudPublicShareUploadResult.Failed(
                (int)response.StatusCode,
                response.ReasonPhrase,
                responseBody.Length);
        }

        /// <summary>
        /// Builds the WebDAV endpoint for a file inside a public share and escapes the remote filename.
        /// </summary>
        public static string GetWebDavFileUrl(ParsedNextcloudUrl url, string remoteFileName) =>
            $"{url.WebDavBaseUrl}/public.php/dav/files/{url.ShareToken}/{Uri.EscapeDataString(remoteFileName)}";

        private static HttpClient CreateHttpClient(ParsedNextcloudUrl url)
        {
            HttpClient httpClient = new();
            httpClient.Timeout = timeout;
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(USER_AGENT);

            string authValue = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{url.ShareToken}:"));
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", authValue);
            httpClient.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");

            return httpClient;
        }
    }

    /// <summary>
    /// Raw HTTP result returned by <see cref="NextcloudPublicShareClient"/>.
    /// Feature-level providers map this transport result to user-facing transfer result codes.
    /// </summary>
    public readonly struct NextcloudPublicShareUploadResult
    {
        public bool Success { get; }
        public int StatusCode { get; }
        public string ReasonPhrase { get; }
        public int ResponseBodyLength { get; }
        public string DetailMessage => Success ? null : $"{StatusCode} {ReasonPhrase}";

        private NextcloudPublicShareUploadResult(
            bool success,
            int statusCode,
            string reasonPhrase,
            int responseBodyLength)
        {
            Success = success;
            StatusCode = statusCode;
            ReasonPhrase = reasonPhrase;
            ResponseBodyLength = responseBodyLength;
        }

        public static NextcloudPublicShareUploadResult Successful() =>
            new(true, 0, null, 0);

        public static NextcloudPublicShareUploadResult Failed(
            int statusCode,
            string reasonPhrase,
            int responseBodyLength) =>
            new(false, statusCode, reasonPhrase, responseBodyLength);
    }
}
