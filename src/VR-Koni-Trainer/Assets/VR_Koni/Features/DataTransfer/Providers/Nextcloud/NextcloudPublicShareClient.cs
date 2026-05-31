using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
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

        private const string PROPFIND_BODY =
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>" +
            "<d:propfind xmlns:d=\"DAV:\">" +
            "<d:prop>" +
            "<d:displayname/>" +
            "<d:getcontentlength/>" +
            "<d:getlastmodified/>" +
            "<d:resourcetype/>" +
            "</d:prop>" +
            "</d:propfind>";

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
        /// Lists the files in the share root using a WebDAV PROPFIND with Depth 1.
        /// Collections (the share root itself and any sub-folders) are skipped; only files are returned.
        /// </summary>
        public static async Task<NextcloudPublicShareListResult> ListAsync(
            ParsedNextcloudUrl url,
            CancellationToken ct = default)
        {
            if (!url.IsValid)
                return NextcloudPublicShareListResult.Failed(0, "Invalid parsed URL");

            using HttpClient httpClient = CreateHttpClient(url);
            string collectionUrl = GetWebDavCollectionUrl(url);

            using HttpRequestMessage request = new(new HttpMethod("PROPFIND"), collectionUrl);
            request.Headers.Add("Depth", "1");
            request.Content = new StringContent(PROPFIND_BODY, Encoding.UTF8, "application/xml");

            using HttpResponseMessage response = await httpClient.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
                return NextcloudPublicShareListResult.Failed((int)response.StatusCode, response.ReasonPhrase);

            string xml = await response.Content.ReadAsStringAsync();
            return NextcloudPublicShareListResult.Successful(ParseFileList(xml));
        }

        /// <summary>
        /// Downloads a file from the public share using WebDAV GET and streams it to a local path.
        /// Progress is reported against the response Content-Length when the server provides it.
        /// </summary>
        public static async Task<NextcloudPublicShareDownloadResult> DownloadAsync(
            ParsedNextcloudUrl url,
            string remoteFileName,
            string localFilePath,
            IProgress<float> progress,
            CancellationToken ct = default)
        {
            if (!url.IsValid)
                return NextcloudPublicShareDownloadResult.Failed(0, "Invalid parsed URL");

            using HttpClient httpClient = CreateHttpClient(url);
            string downloadUrl = GetWebDavFileUrl(url, remoteFileName);

            Debug.Log($"Downloading from: {downloadUrl}");

            using HttpResponseMessage response = await httpClient.GetAsync(
                downloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);

            if (!response.IsSuccessStatusCode)
                return NextcloudPublicShareDownloadResult.Failed((int)response.StatusCode, response.ReasonPhrase);

            string directory = Path.GetDirectoryName(localFilePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            long? contentLength = response.Content.Headers.ContentLength;
            long totalRead = 0;

            using (Stream httpStream = await response.Content.ReadAsStreamAsync())
            using (FileStream fileStream = new(localFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] buffer = new byte[81920];
                int read;
                while ((read = await httpStream.ReadAsync(buffer, 0, buffer.Length, ct)) > 0)
                {
                    await fileStream.WriteAsync(buffer, 0, read, ct);
                    totalRead += read;

                    if (contentLength.HasValue && contentLength.Value > 0)
                        progress?.Report((float)totalRead / contentLength.Value);
                }
            }

            progress?.Report(1.0f);
            return NextcloudPublicShareDownloadResult.Successful(localFilePath);
        }

        /// <summary>
        /// Builds the WebDAV endpoint for a file inside a public share and escapes the remote filename.
        /// </summary>
        public static string GetWebDavFileUrl(ParsedNextcloudUrl url, string remoteFileName) =>
            $"{url.WebDavBaseUrl}/public.php/dav/files/{url.ShareToken}/{Uri.EscapeDataString(remoteFileName)}";

        /// <summary>
        /// Builds the WebDAV collection endpoint (share root) used for listing files.
        /// </summary>
        private static string GetWebDavCollectionUrl(ParsedNextcloudUrl url) =>
            $"{url.WebDavBaseUrl}/public.php/dav/files/{url.ShareToken}/";

        private static IReadOnlyList<NextcloudRemoteFile> ParseFileList(string xml)
        {
            List<NextcloudRemoteFile> files = new();

            if (string.IsNullOrEmpty(xml))
                return files;

            XNamespace d = "DAV:";
            XDocument document = XDocument.Parse(xml);

            foreach (XElement response in document.Descendants(d + "response"))
            {
                XElement prop = response.Descendants(d + "prop").FirstOrDefault();
                if (prop == null)
                    continue;

                bool isCollection = prop.Element(d + "resourcetype")?.Element(d + "collection") != null;
                if (isCollection)
                    continue;

                string name = prop.Element(d + "displayname")?.Value;
                if (string.IsNullOrEmpty(name))
                    name = DeriveNameFromHref(response.Element(d + "href")?.Value);

                if (string.IsNullOrEmpty(name))
                    continue;

                long sizeBytes = ParseLong(prop.Element(d + "getcontentlength")?.Value);
                DateTime lastModifiedUtc = ParseHttpDate(prop.Element(d + "getlastmodified")?.Value);

                files.Add(new NextcloudRemoteFile(name, sizeBytes, lastModifiedUtc));
            }

            return files;
        }

        private static string DeriveNameFromHref(string href)
        {
            if (string.IsNullOrEmpty(href))
                return null;

            string trimmed = href.TrimEnd('/');
            int lastSlash = trimmed.LastIndexOf('/');
            string lastSegment = lastSlash >= 0 ? trimmed.Substring(lastSlash + 1) : trimmed;
            return Uri.UnescapeDataString(lastSegment);
        }

        private static long ParseLong(string value) =>
            long.TryParse(value, out long result) ? result : 0;

        private static DateTime ParseHttpDate(string value) =>
            DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal,
                out DateTimeOffset result)
                ? result.UtcDateTime
                : default;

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

    /// <summary>
    /// A single file entry returned by a public-share listing.
    /// </summary>
    public readonly struct NextcloudRemoteFile
    {
        public string Name { get; }
        public long SizeBytes { get; }
        public DateTime LastModifiedUtc { get; }

        public NextcloudRemoteFile(string name, long sizeBytes, DateTime lastModifiedUtc)
        {
            Name = name;
            SizeBytes = sizeBytes;
            LastModifiedUtc = lastModifiedUtc;
        }
    }

    /// <summary>
    /// Raw HTTP result of a public-share PROPFIND listing.
    /// </summary>
    public readonly struct NextcloudPublicShareListResult
    {
        public bool Success { get; }
        public int StatusCode { get; }
        public string ReasonPhrase { get; }
        public IReadOnlyList<NextcloudRemoteFile> Files { get; }
        public string DetailMessage => Success ? null : $"{StatusCode} {ReasonPhrase}";

        private NextcloudPublicShareListResult(
            bool success,
            int statusCode,
            string reasonPhrase,
            IReadOnlyList<NextcloudRemoteFile> files)
        {
            Success = success;
            StatusCode = statusCode;
            ReasonPhrase = reasonPhrase;
            Files = files;
        }

        public static NextcloudPublicShareListResult Successful(IReadOnlyList<NextcloudRemoteFile> files) =>
            new(true, 0, null, files);

        public static NextcloudPublicShareListResult Failed(int statusCode, string reasonPhrase) =>
            new(false, statusCode, reasonPhrase, Array.Empty<NextcloudRemoteFile>());
    }

    /// <summary>
    /// Raw HTTP result of a public-share file download.
    /// </summary>
    public readonly struct NextcloudPublicShareDownloadResult
    {
        public bool Success { get; }
        public int StatusCode { get; }
        public string ReasonPhrase { get; }
        public string LocalFilePath { get; }
        public string DetailMessage => Success ? null : $"{StatusCode} {ReasonPhrase}";

        private NextcloudPublicShareDownloadResult(
            bool success,
            int statusCode,
            string reasonPhrase,
            string localFilePath)
        {
            Success = success;
            StatusCode = statusCode;
            ReasonPhrase = reasonPhrase;
            LocalFilePath = localFilePath;
        }

        public static NextcloudPublicShareDownloadResult Successful(string localFilePath) =>
            new(true, 0, null, localFilePath);

        public static NextcloudPublicShareDownloadResult Failed(int statusCode, string reasonPhrase) =>
            new(false, statusCode, reasonPhrase, null);
    }
}
