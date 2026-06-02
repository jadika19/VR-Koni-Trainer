using System;
using System.Collections.Generic;
using VR_Koni.Features.DataTransfer.Shared;

namespace VR_Koni.Features.DataTransfer.Data.Import
{
    /// <summary>
    /// Result of listing the review packages available at a remote location.
    /// </summary>
    public class DownloadListResult
    {
        public bool Success { get; private set; }
        public TransferResultCode Code { get; private set; }
        public string DetailMessage { get; private set; }
        public IReadOnlyList<RemotePackageInfo> Packages { get; private set; }

        public static DownloadListResult Successful(IReadOnlyList<RemotePackageInfo> packages) =>
            new()
            {
                Success = true,
                Code = TransferResultCode.Success,
                Packages = packages
            };

        public static DownloadListResult Failed(TransferResultCode code, string detailMessage = null) =>
            new()
            {
                Success = false,
                Code = code,
                DetailMessage = detailMessage,
                Packages = Array.Empty<RemotePackageInfo>()
            };
    }
}
