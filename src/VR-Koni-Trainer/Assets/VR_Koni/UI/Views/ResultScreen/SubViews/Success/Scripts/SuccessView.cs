using UnityEngine.UIElements;
using VR_Koni.UI.Base;

public class SuccessView : IUIView
{
    public VisualElement RootElement { get; private set; }

    private Label LLETZScoreLabel;
    private Label maximumDepthLabel;
    private Label contactTimeLabel;

    public void SetupVisualElements(VisualElement rootElement)
    {
        RootElement = rootElement;
        LLETZScoreLabel = rootElement.Q<Label>("LLETZScoreLabel");
        maximumDepthLabel = rootElement.Q<Label>("MaximumDepthLabel");
        contactTimeLabel = rootElement.Q<Label>("ContactTimeLabel");
    }

    public void SubscribeToEvents()
    {
    }

    public void UnsubscribeFromEvents()
    {
    }

    public void ResetViewSelections() {}

    public void ShowResults(int lletz, float maxDepth, float contactTime)
    {
        LLETZScoreLabel.text = lletz.ToString();
        maximumDepthLabel.text = maxDepth.ToString("F1") + " mm";
        contactTimeLabel.text = contactTime.ToString("F2") + " s";
    }
}
