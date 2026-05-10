namespace VR_Koni.Core.Services
{
    public enum PlatformContext
    {
        QuestVr,     // Android + XR subsystem active — always VR
        PcWithVr,    // Windows/Mac with XR available — ConsultationRoom 2D, operation VR
        Tablet        // Android/iOS/Windows without XR — always 2D
    }

    public interface IPlatformService
    {
        PlatformContext Platform { get; }
        bool IsVrCapable { get; }   // shorthand: QuestVr || PcWithVr
    }
}
