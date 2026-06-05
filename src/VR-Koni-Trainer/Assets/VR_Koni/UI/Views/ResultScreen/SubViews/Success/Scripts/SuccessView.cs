
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.Core;
using VR_Koni.UI.Base;

public class SuccessView : IUIView
{
    public VisualElement RootElement { get; private set; }

    private Label LLETZScoreLabel;
    private Label maximumDepthLabel;
    private Label contactTimeLabel;
    private Label coneReminderLabel;

    private LocalizedString coneReminderLocalized;

    private const int ReminderDailyLimit = 2;

    public void SetupVisualElements(VisualElement rootElement)
    {
        InitializeLocalization();

        RootElement = rootElement;
        LLETZScoreLabel = rootElement.Q<Label>("LLETZScoreLabel");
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
    }

    public void SubscribeToEvents()
    {
    }

    public void UnsubscribeFromEvents()
    {
    }

    public void ResetViewSelections() { }

    public void ShowResults(int lletz, float maxDepth, float contactTime, int successfulSurgeriesToday)
    {
        LLETZScoreLabel.text = lletz.ToString();
        maximumDepthLabel.text = maxDepth.ToString("F1") + " mm";
        contactTimeLabel.text = contactTime.ToString("F2") + " s";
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
}
