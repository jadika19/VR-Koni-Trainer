namespace VR_Koni.Core.Services
{
    
    public interface IPlatformCapabilities
    {
        bool CanPerformOperations { get; }  //perform operations quest/pc+valve index
        bool CanHandleReviewSources { get; } //download and select all devices
        bool CanUploadReviewSources { get; } //upload data quest/pc+valve index
        bool UsesTouchUi { get; } //Tablet
        bool UsesWorldSpaceConsultationUi { get; } //quest only

    }
}
