namespace VR_Koni.Features.DataTransfer.Data.Export
{
    /// <summary>
    /// Progress report emitted by export/upload services.
    /// 
    /// StatusMessageKey is a key in the "Export" string table,
    /// resolved to localized text by the presenter layer.
    /// Services never depend on UnityEngine.Localization.
    /// </summary>
    public class ExportProgress
    {
        public ExportPhase Phase { get; }
        public float Percent { get; }
        public string StatusMessageKey { get; }

        public ExportProgress(ExportPhase phase, float percent, string statusMessageKey)
        {
            Phase = phase;
            Percent = percent;
            StatusMessageKey = statusMessageKey;
        }
    }
}
