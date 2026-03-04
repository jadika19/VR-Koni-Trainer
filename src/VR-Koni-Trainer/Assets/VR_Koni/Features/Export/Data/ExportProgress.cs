namespace VR_Koni.Features.Export.Data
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
        public ExportPhase Phase { get; init; }
        public float Percent { get; init; }
        public string StatusMessageKey { get; init; }

        public ExportProgress(ExportPhase phase, float percent, string statusMessageKey)
        {
            Phase = phase;
            Percent = percent;
            StatusMessageKey = statusMessageKey;
        }
    }
}
