using UnityEngine.UIElements;

namespace VR_Koni.UI.Common.Scripts.Components.Dialog
{
    /// <summary>
    /// Content-component for progress with optional error.
    /// </summary>
    public class ProgressContent : VisualElement
    {
        private static readonly string ussClassName = "progress-content";
        private static readonly string barClassName = "progress-content__bar";
        private static readonly string errorClassName = "progress-content__error";

        private readonly ProgressBar progressBar;
        private readonly TextElement statusText;
        private readonly TextElement errorText;

        /// <summary>
        /// progress value.
        /// </summary>
        public float Value => progressBar.value;

        /// <summary>
        /// True, if progress >= 100 ist.
        /// </summary>
        public bool IsComplete => progressBar.value >= 100f;

        public ProgressContent(float initialValue = 0f, string title = null)
        {
            AddToClassList(ussClassName);

            progressBar = new ProgressBar();
            progressBar.AddToClassList(barClassName);
            progressBar.lowValue = 0;
            progressBar.highValue = 100;
            progressBar.value = initialValue;
            progressBar.title = string.Empty;
            Add(progressBar);

            statusText = new TextElement();
            statusText.AddToClassList("dialog__description");
            statusText.text = title ?? string.Empty;
            Add(statusText);

            errorText = new TextElement();
            errorText.AddToClassList(errorClassName);
            // Initial hidden via USS (.progress-content__error { display: none; })
            Add(errorText);
        }

        /// <summary>
        /// Update Progress.
        /// </summary>
        public void UpdateProgress(float value, string title = null)
        {
            progressBar.value = value;
            statusText.text = title ?? string.Empty;
        }

        /// <summary>
        /// Show ErrorMessage.
        /// </summary>
        public void ShowError(string message)
        {
            errorText.text = message ?? string.Empty;
            errorText.style.display =
                string.IsNullOrEmpty(message) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>
        /// Hide ErrorMessage.
        /// </summary>
        public void ClearError()
        {
            ShowError(null);
        }
    }
}
