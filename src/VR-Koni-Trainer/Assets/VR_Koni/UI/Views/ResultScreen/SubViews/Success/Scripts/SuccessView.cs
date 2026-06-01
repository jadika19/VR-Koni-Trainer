using System;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using VR_Koni.UI.Base;

public class SuccessView : IUIView
{
    public VisualElement RootElement { get; private set; }

    private Label LLETZScoreLabel;
    private Label maximumDepthLabel;
    private Label contactTimeLabel;
    private Label coneReminderLabel;

    private const string ReminderCountKeyPrefix = "ResultConeReminderCount";
    private const string ReminderDateKeyPrefix = "ResultConeReminderDate";
    private const int ReminderDailyLimit = 2;

    public void SetupVisualElements(VisualElement rootElement)
    {
        RootElement = rootElement;
        LLETZScoreLabel = rootElement.Q<Label>("LLETZScoreLabel");
        maximumDepthLabel = rootElement.Q<Label>("MaximumDepthLabel");
        contactTimeLabel = rootElement.Q<Label>("ContactTimeLabel");
        coneReminderLabel = rootElement.Q<Label>("ConeReminderLabel");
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

        coneReminderLabel.text = GetReminderText();
        coneReminderLabel.SetIsVisible(true);
        PlayerPrefs.SetInt(countKey, shownCount + 1);
        PlayerPrefs.SetString(dateKey, today);
        PlayerPrefs.Save();
    }

    private static string GetReminderText()
    {
        //TODO: Use localization system instead of hardcoding English/German text. For now, just show German if the locale starts with "de", otherwise English.
        string localeCode = LocalizationSettings.SelectedLocale?.Identifier.Code ?? "en";
        // Keep it simple: use German when the locale starts with "de", otherwise English.
        if (localeCode.StartsWith("de", StringComparison.OrdinalIgnoreCase))
        {
            return "Nimm das Konisat in die Hand und untersuche es genau: Hat es die typische Kegelform? Sind die R\u00e4nder vollst\u00e4ndig frei? Ist die Tiefe in der Mitte am gr\u00f6\u00dften \u2013 und nicht \u00fcberall gleich?";
        }

        return "Pick up the cone specimen and examine it carefully: Does it have the typical cone shape? Are all margins fully clear? Is the depth greatest at the center \u2014 not uniform throughout?";
    }
}
