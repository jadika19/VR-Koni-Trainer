namespace VR_Koni.Features.DataTransfer.Data.Import
{
    /// <summary>
    /// States of the review-package import flow.
    /// Used to communicate the current phase to the UI.
    /// </summary>
    public enum ImportPhase
    {
        Idle,
        Downloading,
        Extracting,
        Validating,
        Committing,
        Success,
        Failed,
        Cancelled
    }
}
