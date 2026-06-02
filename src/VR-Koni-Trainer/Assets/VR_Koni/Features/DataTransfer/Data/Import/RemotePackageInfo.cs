using System;

namespace VR_Koni.Features.DataTransfer.Data.Import
{
    /// <summary>
    /// A review package available at a remote location, as surfaced to the import UI.
    /// </summary>
    public class RemotePackageInfo
    {
        public string FileName { get; }
        public long SizeBytes { get; }
        public DateTime LastModifiedUtc { get; }

        public RemotePackageInfo(string fileName, long sizeBytes, DateTime lastModifiedUtc)
        {
            FileName = fileName;
            SizeBytes = sizeBytes;
            LastModifiedUtc = lastModifiedUtc;
        }
    }
}
