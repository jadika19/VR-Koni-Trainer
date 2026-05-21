namespace VR_Koni.Features.DataTransfer.Data.Export
{
    /// <summary>
    /// States of the export/upload flow.
    /// Used by ExportState to communicate the current phase to the UI.
    /// </summary>
    public enum ExportPhase
    {
        Idle,
        Exporting,
        Preparing,
        Zipping,
        Uploading,
        Success,
        Failed,
        Cancelled
    }
}
