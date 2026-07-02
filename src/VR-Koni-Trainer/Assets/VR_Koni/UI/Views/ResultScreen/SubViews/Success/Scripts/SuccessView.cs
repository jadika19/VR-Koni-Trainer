
using UnityEngine.Localization;
using UnityEngine.UIElements;
using System;
using VR_Koni.Core;
using VR_Koni.Domain;
using VR_Koni.UI.Base;

public class SuccessView : IUIView
{
    public VisualElement RootElement { get; private set; }

    private Label lletzScoreLabel;
    private Label lletzFeedbackLabel;
    private Label maximumDepthLabel;
    private Label contactTimeLabel;
    private LocalizedString currentLLETZFeedback;
    private Label coneReminderLabel;

    private LocalizedString coneReminderLocalized;
    private LocalizedString referenceRangeStringTemplate; 

    private const int ReminderDailyLimit = 2;

    public void SetupVisualElements(VisualElement rootElement)
    {
        InitializeLocalization();

        RootElement = rootElement;
        lletzScoreLabel = rootElement.Q<Label>("LLETZScoreLabel");
        lletzFeedbackLabel = rootElement.Q<Label>("LLETZFeedbackLabel");
        maximumDepthLabel = rootElement.Q<Label>("MaximumDepthLabel");
        contactTimeLabel = rootElement.Q<Label>("ContactTimeLabel");
        coneReminderLabel = rootElement.Q<Label>("ConeReminderLabel");
    }

    private void InitializeLocalization()
    {
        coneReminderLocalized = new LocalizedString
        {
            TableReference = ProjectConstants.StringTableOperation,
            TableEntryReference = "Result.ConeReminder"
        };
        
        referenceRangeStringTemplate = new LocalizedString
        {
            TableReference = ProjectConstants.StringTableOperation,
            TableEntryReference = "ReferenceRangeStringTemplate"
        };
    }

    public void SubscribeToEvents()
    {
    }

    public void UnsubscribeFromEvents()
    {
        ClearLLETZFeedback();
    }

    public void ResetViewSelections() { }

    public void ShowResults(
        int lletz,
        float maxDepth,
        int refMin,
        int refMax,
        float contactTime, 
        LLETZScoreFeedbackCategory feedbackCategory,
        int successfulSurgeriesToday)
    {
        lletzScoreLabel.text = lletz.ToString();
        maximumDepthLabel.text = $"{Math.Ceiling(maxDepth)} mm ({GetReferenceRangeText(refMin, refMax)})";
        contactTimeLabel.text = contactTime.ToString("F2") + " s";
        SetLLETZFeedback(feedbackCategory);
        UpdateConeReminder(successfulSurgeriesToday);
    }
     private void UpdateConeReminder(int successfulSurgeriesToday)
    {
        if (coneReminderLabel == null) return;

        // Show at most twice per day per user based on current day's successful surgeries.
        // Because the surgery counter is requested after the operation, we have to compare if the value is above the limit, not if it is equal or above
        if (successfulSurgeriesToday > ReminderDailyLimit)
        {
            coneReminderLabel.SetIsVisible(false);
            return;
        }

        coneReminderLabel.text = coneReminderLocalized?.GetLocalizedString() ?? string.Empty;
        coneReminderLabel.SetIsVisible(true);
    }
    
    private void SetLLETZFeedback(LLETZScoreFeedbackCategory feedbackCategory)
    {
        ClearLLETZFeedback();
        /* ToDo: Discuss, if we should delete this part permanently.
        currentLLETZFeedback = new LocalizedString(
            ProjectConstants.StringTableOperation,
            GetLLETZFeedbackKey(feedbackCategory));

        lletzFeedbackLabel.text = currentLLETZFeedback.GetLocalizedString();
        currentLLETZFeedback.StringChanged += UpdateLLETZFeedback;
        */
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
    
    private string GetReferenceRangeText(int min, int max)
    {
        return referenceRangeStringTemplate.GetLocalizedString(min, max);
    }
}
