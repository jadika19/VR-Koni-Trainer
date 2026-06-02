using System;

namespace VR_Koni.Domain
{
    /// <summary>
    /// A review package available for download from the configured Nextcloud share, as surfaced to
    /// the import UI. DeviceId and UploadedAt are derived from the remote file name convention; the
    /// authoritative device name only becomes available from the manifest after download, so it is
    /// best-effort here.
    /// </summary>
    public class NextcloudReviewPackageEntry
    {
        public string RemotePath { get; set; }
        public string DeviceName { get; set; }
        public string DeviceId { get; set; }
        public DateTime UploadedAt { get; set; }
        public long FileSizeBytes { get; set; }
    }
}
