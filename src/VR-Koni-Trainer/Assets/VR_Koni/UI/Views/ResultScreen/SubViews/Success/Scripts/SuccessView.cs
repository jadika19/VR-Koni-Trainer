using System;
using UnityEngine;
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

    private const string ReminderCountKeyPrefix = "ResultConeReminderCount";
    private const string ReminderDateKeyPrefix = "ResultConeReminderDate";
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

    public void ShowResults(int lletz, float maxDepth, float contactTime, string username)
    {
        LLETZScoreLabel.text = lletz.ToString();
        maximumDepthLabel.text = maxDepth.ToString("F1") + " mm";
        contactTimeLabel.text = contactTime.ToString("F2") + " s";
        UpdateConeReminder(username);
    }

    private void UpdateConeReminder(string username)
    {
        if (coneReminderLabel == null)
            return;

        string sanitizedUser = string.IsNullOrWhiteSpace(username) ? "unknown" : username.Trim();
        string dateKey = $"{ReminderDateKeyPrefix}.{sanitizedUser}";
        string countKey = $"{ReminderCountKeyPrefix}.{sanitizedUser}";
        string today = DateTime.Now.ToString("yyyy-MM-dd");

        string lastDate = PlayerPrefs.GetString(dateKey, string.Empty);
        int shownCount = PlayerPrefs.GetInt(countKey, 0);

        // Reset daily count on local date change.
        if (!string.Equals(lastDate, today, StringComparison.Ordinal))
        {
            shownCount = 0;
            PlayerPrefs.SetString(dateKey, today);
            PlayerPrefs.SetInt(countKey, 0);
        }

        // Show at most twice per day per user.
        if (shownCount >= ReminderDailyLimit)
        {
            coneReminderLabel.SetIsVisible(false);
            return;
        }

        coneReminderLabel.text = coneReminderLocalized?.GetLocalizedString() ?? string.Empty;
        coneReminderLabel.SetIsVisible(true);
        PlayerPrefs.SetInt(countKey, shownCount + 1);
        PlayerPrefs.SetString(dateKey, today);
        PlayerPrefs.Save();
    }
}
