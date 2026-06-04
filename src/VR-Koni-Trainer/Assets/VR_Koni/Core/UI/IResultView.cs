namespace VR_Koni.Core.UI
{
    public interface IResultView
    {
        void ShowSuccess(int lletz, float maxDepth, float contactTime, int successfulSurgeriesToday);
        void ShowFailure(string description);
    }
}
