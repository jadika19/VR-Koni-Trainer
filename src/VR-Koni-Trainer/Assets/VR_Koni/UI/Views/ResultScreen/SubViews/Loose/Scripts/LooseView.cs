using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.Domain;
using VR_Koni.UI.Base;

public class LooseView : IUIView
{
    public VisualElement RootElement { get; private set; }

    private Label descriptionOfMistakeLabel;
    private Label lletzFeedbackLabel;
    private LocalizedString currentLLETZFeedback;
    
    public void SetupVisualElements(VisualElement rootElement)
    {
        RootElement = rootElement;
        descriptionOfMistakeLabel = rootElement.Q<Label>("DescriptionOfMistakeLabel");
        lletzFeedbackLabel = rootElement.Q<Label>("LLETZFeedbackLabel");
    }

    public void SubscribeToEvents()
    {
    }

    public void UnsubscribeFromEvents()
    {
        ClearLLETZFeedback();
    }

    public void ResetViewSelections() {}

    public void ShowMistake(string description, LLETZScoreFeedbackCategory feedbackCategory)
    {
        descriptionOfMistakeLabel.text = description;
        SetLLETZFeedback(feedbackCategory);
    }

    private void SetLLETZFeedback(LLETZScoreFeedbackCategory feedbackCategory)
    {
        ClearLLETZFeedback();

        currentLLETZFeedback = new LocalizedString(
            ProjectConstants.StringTableOperation,
            GetLLETZFeedbackKey(feedbackCategory));

        lletzFeedbackLabel.text = currentLLETZFeedback.GetLocalizedString();
        currentLLETZFeedback.StringChanged += UpdateLLETZFeedback;
    }

    private void ClearLLETZFeedback()
    {
        if (currentLLETZFeedback != null)
            currentLLETZFeedback.StringChanged -= UpdateLLETZFeedback;

        currentLLETZFeedback = null;
    }

    private void UpdateLLETZFeedback(string value)
    {
        lletzFeedbackLabel.text = value;
    }

    private static string GetLLETZFeedbackKey(LLETZScoreFeedbackCategory feedbackCategory)
    {
        switch (feedbackCategory)
        {
            case LLETZScoreFeedbackCategory.Perfect:
                return "LLETZFeedback.Result.Perfect";
            case LLETZScoreFeedbackCategory.VeryGood:
                return "LLETZFeedback.Result.VeryGood";
            case LLETZScoreFeedbackCategory.Acceptable:
                return "LLETZFeedback.Result.Acceptable";
            case LLETZScoreFeedbackCategory.NotAcceptable:
                return "LLETZFeedback.Result.NotAcceptable";
            default:
                return "LLETZFeedback.Result.NotAcceptable";
        }
    }
}
