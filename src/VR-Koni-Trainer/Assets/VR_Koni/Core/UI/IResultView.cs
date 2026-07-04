using VR_Koni.Domain;

namespace VR_Koni.Core.UI
{
    public interface IResultView
    {
        void ShowSuccess(int lletz, float maxDepth, int refMin, int refMax, float contactTime, LLETZScoreFeedbackCategory feedbackCategory, int successfulSurgeriesToday);
        void ShowFailure(string description);
    }
}
