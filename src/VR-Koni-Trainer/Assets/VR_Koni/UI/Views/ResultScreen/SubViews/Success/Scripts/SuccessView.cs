using System.Linq;
using UnityEngine.UIElements;
using VR_Koni;
using VR_Koni.UI.Base;
using VR_Koni.UserData;
using Surgery = VR_Koni.Domain.Surgery;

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
        GameManager.Instance.OnGameStateChanged += SetResults;
    }

    public void UnsubscribeFromEvents()
    {
        GameManager.Instance.OnGameStateChanged -= SetResults;
    }

    public void ResetViewSelections() {}

    private void SetResults(GameManager.GameState newState)
    {
        if (newState is GameManager.GameState.OperationDone)
        {
            if (DataManager.Instance.CurrentUser.Surgeries.Count < 1)
            {
                return;
            }

            Surgery s = DataManager.Instance.CurrentUser.Surgeries.Last();

            LLETZScoreLabel.text = s.LLETZ.ToString();
            maximumDepthLabel.text = s.MaxDepthInMm.ToString("F1") + " mm";
            contactTimeLabel.text = s.ContactTimeInSeconds.ToString("F2") + " s";
        }
    }
}
