using UnityEngine.UIElements;
using VR_Koni.UI.Base;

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
    }

    public void UnsubscribeFromEvents()
    {
    }

    public void ResetViewSelections() {}

    public void ShowMistake(string description)
    {
        descriptionOfMistakeLabel.text = description;
    }
}
