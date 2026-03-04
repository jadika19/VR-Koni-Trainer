namespace VR_Koni.Features.Export.Data
{
    /// <summary>
    /// States of the export/upload flow.
    /// Used by ExportViewModel to communicate the current phase to the UI.
    /// </summary>
    public enum ExportPhase
    {
        Idle,
        Confirming,
        Exporting,
        Preparing,
        Zipping,
        Uploading,
        Success,
        Failed,
        Cancelled
    }
}
