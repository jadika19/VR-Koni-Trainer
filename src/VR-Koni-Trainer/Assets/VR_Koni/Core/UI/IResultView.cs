using VR_Koni.Domain;

namespace VR_Koni.Core.UI
{
    public interface IResultView
    {
        void ShowSuccess(
            int lletz,
            float maxDepth,
            float contactTime,
            LLETZScoreFeedbackCategory feedbackCategory);

        void ShowFailure(string description, LLETZScoreFeedbackCategory feedbackCategory);
    }
}
