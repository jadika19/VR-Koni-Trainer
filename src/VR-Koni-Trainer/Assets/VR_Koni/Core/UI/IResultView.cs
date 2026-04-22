namespace VR_Koni.Core.UI
{
    public interface IResultView
    {
        void ShowSuccess(int lletz, float maxDepth, float contactTime);
        void ShowFailure(string description);
    }
}
