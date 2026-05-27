namespace VR_Koni.Features.DataTransfer.Shared
{
    /// <summary>
    /// Stable result code for transfer operations.
    /// </summary>
    public enum TransferResultCode
    {
        Success,
        Failed,
        Error,
        ProviderNotReady,
        FileNotFound
    }

    /// <summary>
    /// Result of a transfer operation.
    /// </summary>
    public class TransferResult
    {
        public bool Success { get; private set; }
        public TransferResultCode Code { get; private set; }
        public string DetailMessage { get; private set; }
        public string TransferUrl { get; private set; }

        public static TransferResult Successful(string transferUrl = null) =>
            new()
            {
                Success = true,
                Code = TransferResultCode.Success,
                TransferUrl = transferUrl
            };

        public static TransferResult Failed(TransferResultCode code, string detailMessage = null) =>
            new()
            {
                Success = false,
                Code = code,
                DetailMessage = detailMessage
            };
    }
}
