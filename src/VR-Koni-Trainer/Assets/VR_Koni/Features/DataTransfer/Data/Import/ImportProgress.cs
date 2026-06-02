namespace VR_Koni.Features.DataTransfer.Data.Import
{
    /// <summary>
    /// Progress report emitted by the review-package import pipeline.
    ///
    /// StatusMessageKey is a localization key resolved to localized text by the presenter layer.
    /// Services never depend on UnityEngine.Localization.
    /// </summary>
    public class ImportProgress
    {
        public ImportPhase Phase { get; }
        public float Percent { get; }
        public string StatusMessageKey { get; }

        public ImportProgress(ImportPhase phase, float percent, string statusMessageKey)
        {
            Phase = phase;
            Percent = percent;
            StatusMessageKey = statusMessageKey;
        }
    }
}
