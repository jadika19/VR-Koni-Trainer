using System.Linq;
using UnityEngine.UIElements;
using VR_Koni;
using VR_Koni.OperationRoom;
using VR_Koni.UI.Common.Scripts.Helper;
using VR_Koni.UserData;

public class LooseView : IUIView
{
    public VisualElement RootElement { get; private set; }

    private Label descriptionOfMistakeLabel;
    
    public void SetupVisualElements(VisualElement rootElement)
    {
        RootElement = rootElement;
        descriptionOfMistakeLabel = rootElement.Q<Label>("DescriptionOfMistakeLabel");
    }

    public void SubscribeToEvents()
    {
        GameManager.Instance.OnGameStateChanged += SetMistakes;
    }

    public void UnsubscribeFromEvents()
    {
        GameManager.Instance.OnGameStateChanged -= SetMistakes;
    }

    public void ResetViewSelections() {}

    private void SetMistakes(GameManager.GameState newState)
    {
        if (newState is GameManager.GameState.OperationFailed)
        {
            descriptionOfMistakeLabel.text = FailureChecker.GetLoseCriteriaAsString(GameManager.Instance.loseCriteria[0]);
        }
    }
}
