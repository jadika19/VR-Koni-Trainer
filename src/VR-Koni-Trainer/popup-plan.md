Popup Refactor Plan (UI Toolkit, C# only, modal dialog)

Goal
Replace the current PopupView with a reusable, builder-based modal dialog that is C#-only, supports multiple instances per view/scene, and keeps UI Toolkit usage (USS classes, VisualElements). Header + description + 1 button are mandatory. Optional content is mutually exclusive: progress bar OR checkbox (description is always present).

Design overview
- Dialog: a VisualElement built by a builder, styled via USS class names. It will handle its own full-screen modal presentation properties by occupying the full screen and blocking interactions with elements behind it.
- DialogBuilder: fluent API to configure content and buttons; builds a Dialog instance.
- DialogOptions: immutable data the builder validates before creation. Consider making this a C# `record` for immutability.
- Optional typed dialogs (thin wrappers) can sit on top of the builder for common cases (confirm, progress, checkbox).

Implementation plan
1) Create dialog + builder
- File: Assets/VR_Koni/UI/Common/Scripts/Popup/Dialog.cs
- File: Assets/VR_Koni/UI/Common/Scripts/Popup/DialogBuilder.cs
- File: Assets/VR_Koni/Scripts/Constants/AppConstants.cs (new file to define common application constants)
- Dialog builds the visual tree in C# (no UXML).
- Builder validates constraints:
  - Header required.
  - Description required.
  - Primary button required.
  - At most one of: progress, checkbox.

2) Update USS styles
- File: Assets/VR_Koni/UI/Common/Styles/Components/PopupView.uss (or new Dialog.uss)
- Reuse existing classes where possible; rename to dialog-specific classes for clarity.

3) Replace old PopupView usage
- Main menu, settings, login/register flows.
- Use the builder for each dialog type.
- Keep localization via LocalizedString and SetBinding where appropriate.

4) Optional pooling
- If popup frequency is high, keep a single Dialog instance and update its content.
- Otherwise create dialog per show; both are supported by the view root.

5) Result-based API (no factory)
- Use a DialogResult return instead of per-control callbacks.
- Buttons use fixed roles: Ok / Cancel (or Ok only).
- Checkbox value is returned alongside the result when present.

Core C# code (baseline)

Dialog.cs
```csharp
using System;
using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace VR_Koni.UI.Common.Scripts.Popup
{
    public class Dialog : VisualElement
    {
        public static readonly string ussClassName = "dialog";
        public static readonly string headerClassName = "dialog__header";
        public static readonly string contentClassName = "dialog__content";
        public static readonly string descriptionClassName = "dialog__description";
        public static readonly string progressClassName = "dialog__progress";
        public static readonly string errorClassName = "dialog__error";
        public static readonly string checkboxRowClassName = "dialog__checkbox-row";
        public static readonly string checkboxLabelClassName = "dialog__checkbox-label";
        public static readonly string buttonsClassName = "dialog__buttons";
        public static readonly string primaryButtonClassName = "dialog__primary";
        public static readonly string secondaryButtonClassName = "dialog__secondary";

        private readonly Label headerLabel;
        private readonly VisualElement contentContainer;
        private readonly VisualElement buttonsContainer;
        private readonly Button primaryButton;
        private Button secondaryButton;
        private ProgressBar progressBar;
        private TextElement errorText;

        private readonly Action<DialogCloseResult> onClose;
        private Toggle checkboxToggle;

        public Dialog(DialogOptions options)
        {
            AddToClassList(ussClassName);
            style.position = Position.Absolute;
            style.left = 0;
            style.top = 0;
            style.right = 0;
            style.bottom = 0;
            pickingMode = PickingMode.Position;

            headerLabel = new Label();
            headerLabel.AddToClassList(headerClassName);
            Add(headerLabel);

            contentContainer = new VisualElement();
            contentContainer.AddToClassList(contentClassName);
            Add(contentContainer);

            buttonsContainer = new VisualElement();
            buttonsContainer.AddToClassList(buttonsClassName);
            Add(buttonsContainer);

            primaryButton = new Button();
            primaryButton.AddToClassList(primaryButtonClassName);
            buttonsContainer.Add(primaryButton);

            if (options.SecondaryButtonText != null)
            {
                secondaryButton = new Button();
                secondaryButton.AddToClassList(secondaryButtonClassName);
                buttonsContainer.Add(secondaryButton);
            }

            onClose = options.OnClose;

            ApplyOptions(options);
        }

        private void ApplyOptions(DialogOptions options)
        {
            SetLocalizedText(headerLabel, options.Header);

            var description = new TextElement();
            description.AddToClassList(descriptionClassName);
            SetLocalizedText(description, options.Description);
            contentContainer.Add(description);

            if (options.Progress != null)
            {
                progressBar = new ProgressBar();
                progressBar.AddToClassList(progressClassName);
                progressBar.lowValue = 0;
                progressBar.highValue = 100;
                progressBar.value = options.Progress.Value;
                progressBar.title = options.Progress.Title ?? string.Empty;
                contentContainer.Add(progressBar);

                errorText = new TextElement();
                errorText.AddToClassList(errorClassName);
                errorText.style.display = DisplayStyle.None;
                contentContainer.Add(errorText);
            }

            if (options.Checkbox != null)
            {
                var row = new VisualElement();
                row.AddToClassList(checkboxRowClassName);

                var label = new Label();
                label.AddToClassList(checkboxLabelClassName);
                SetLocalizedText(label, options.Checkbox.Label);

                checkboxToggle = new Toggle { value = options.Checkbox.DefaultValue };
                checkboxToggle.SetEnabled(options.Checkbox.Interactable);

                row.Add(label);
                row.Add(checkboxToggle);
                contentContainer.Add(row);
            }

            SetLocalizedText(primaryButton, options.PrimaryButtonText);
            primaryButton.clicked += () => Close(DialogResult.Ok);

            if (secondaryButton != null)
            {
                SetLocalizedText(secondaryButton, options.SecondaryButtonText);
                secondaryButton.clicked += () => Close(DialogResult.Cancel);
            }
        }

        public void UpdateProgress(float value, string title = null)
        {
            if (progressBar == null)
                return;

            progressBar.value = value;
            progressBar.title = title ?? string.Empty;

            bool isComplete = value >= 100f;
            primaryButton.SetEnabled(isComplete);
            if (secondaryButton != null)
                secondaryButton.SetEnabled(!isComplete);
        }

        public void UpdateError(string message)
        {
            if (errorText == null)
                return;

            errorText.text = message ?? string.Empty;
            errorText.style.display = string.IsNullOrEmpty(message) ? DisplayStyle.None : DisplayStyle.Flex;
        }
        private void Close(DialogResult result)
        {
            var payload = new DialogCloseResult
            {
                Result = result,
                CheckboxValue = checkboxToggle != null ? checkboxToggle.value : (bool?)null
            };
            onClose?.Invoke(payload);
        }

        private static void SetLocalizedText(TextElement element, LocalizedString text)
        {
            if (text != null)
            {
                element.text = text.GetLocalizedString();
            }
        }
    }
}
```

DialogBuilder.cs
```csharp
using System;
using UnityEngine.Localization;
using VR_Koni.Scripts.Constants; // Added for AppConstants

namespace VR_Koni.UI.Common.Scripts.Popup
{
    public class DialogBuilder
    {
        private LocalizedString header;
        private LocalizedString primaryButtonText;
        private LocalizedString secondaryButtonText;
        private Action<DialogCloseResult> onClose;
        private LocalizedString description;
        private DialogProgress progress;
        private DialogCheckbox checkbox;

        public DialogBuilder WithHeader(LocalizedString value)
        {
            header = value;
            return this;
        }

        public DialogBuilder WithPrimaryButton(LocalizedString text = null)
        {
            primaryButtonText = text ?? DialogLocalization.L(AppConstants.UiToolKitLocalizationTableName, "Ok");
            return this;
        }

        public DialogBuilder WithSecondaryButton(LocalizedString text = null)
        {
            secondaryButtonText = text ?? DialogLocalization.L(AppConstants.UiToolKitLocalizationTableName, "Cancel");
            return this;
        }

        public DialogBuilder WithDescription(LocalizedString value)
        {
            description = value;
            return this;
        }

        public DialogBuilder WithProgress(float value, string title = null)
        {
            progress = new DialogProgress { Value = value, Title = title };
            checkbox = null;
            return this;
        }

        public DialogBuilder WithCheckbox(LocalizedString label, bool defaultValue, bool interactable)
        {
            checkbox = new DialogCheckbox
            {
                Label = label,
                DefaultValue = defaultValue,
                Interactable = interactable
            };
            progress = null;
            return this;
        }

        public DialogBuilder OnClose(Action<DialogCloseResult> handler)
        {
            onClose = handler;
            return this;
        }

        public Dialog Build()
        {
            if (header == null)
                throw new ArgumentException("Dialog header is required.");
            if (description == null)
                throw new ArgumentException("Dialog description is required.");
            if (primaryButtonText == null)
                primaryButtonText = DialogLocalization.L(AppConstants.UiToolKitLocalizationTableName, "Ok");

            var options = new DialogOptions
            {
                Header = header,
                PrimaryButtonText = primaryButtonText,
                SecondaryButtonText = secondaryButtonText,
                OnClose = onClose,
                Description = description,
                Progress = progress,
                Checkbox = checkbox
            };

            return new Dialog(options);
        }
    }
}
```

DialogOptions.cs
```csharp
using System;
using UnityEngine.Localization;

namespace VR_Koni.UI.Common.Scripts.Popup
{
    // Consider making DialogOptions a C# 'record' for immutability.
    public record DialogOptions // Changed to record
    {
        public LocalizedString Header { get; init; }
        public LocalizedString PrimaryButtonText { get; init; }
        public LocalizedString SecondaryButtonText { get; init; }
        public Action<DialogCloseResult> OnClose { get; init; }
        public LocalizedString Description { get; init; }
        public DialogProgress Progress { get; init; }
        public DialogCheckbox Checkbox { get; init; }
    }

    public record DialogProgress // Changed to record
    {
        public float Value { get; init; }
        public string Title { get; init; }
    }

    public record DialogCheckbox // Changed to record
    {
        public LocalizedString Label { get; init; }
        public bool DefaultValue { get; init; }
        public bool Interactable { get; init; }
    }

    public enum DialogResult
    {
        Ok,
        Cancel
    }

    public record DialogCloseResult // Changed to record
    {
        public DialogResult Result { get; init; }
        public bool? CheckboxValue { get; init; }
    }
}
```

AppConstants.cs (New File)
```csharp
namespace VR_Koni.Scripts.Constants
{
    public static class AppConstants
    {
        public const string UiToolKitLocalizationTableName = "UI Toolkit Localization"; // Example table name, adjust as needed
        // Add other application-wide constants here
    }
}
```

Localization helper (table once, keys per field)
```csharp
using UnityEngine.Localization;
using VR_Koni.Scripts.Constants; // Added for AppConstants

public static class DialogLocalization
{
    // The 'L' helper now uses AppConstants as a default for the localization table
    public static LocalizedString L(string key, string table = AppConstants.UiToolKitLocalizationTableName)
    {
        return new LocalizedString { TableReference = table, TableEntryReference = key };
    }
}
```

Usage examples

1) Export with progress
```csharp
var dialog = new DialogBuilder()
    .WithHeader(DialogLocalization.L("ExportHeader"))
    .WithDescription(DialogLocalization.L("ExportDescription"))
    .WithProgress(0, "0%")
    .WithPrimaryButton(DialogLocalization.L("Cancel"))
    .OnClose(result =>
    {
        if (result.Result == DialogResult.Ok || result.Result == DialogResult.Cancel)
            CancelExport();

        dialog.RemoveFromHierarchy();
    })
    .Build();

rootElement.Add(dialog);

// Later, update progress:
dialog.UpdateProgress(42f, "42%");

// Show an error message (optional):
dialog.UpdateError("Export failed: network timeout.");
```

2) Cancel and Ok (generic confirm)
```csharp
var dialog = new DialogBuilder()
    .WithHeader(DialogLocalization.L("ConfirmHeader"))
    .WithDescription(DialogLocalization.L("ConfirmDescription"))
    .WithPrimaryButton(DialogLocalization.L("Ok"))
    .WithSecondaryButton(DialogLocalization.L("Cancel"))
    .OnClose(result =>
    {
        if (result.Result == DialogResult.Ok)
            ApplyChanges();

        dialog.RemoveFromHierarchy();
    })
    .Build();

rootElement.Add(dialog);
```

3) Simple message box
```csharp
var dialog = new DialogBuilder()
    .WithHeader(DialogLocalization.L("MessageHeader"))
    .WithDescription(DialogLocalization.L("MessageBody"))
    .WithPrimaryButton(DialogLocalization.L("Ok"))
    .OnClose(_ => dialog.RemoveFromHierarchy())
    .Build();

rootElement.Add(dialog);
```

4) Checkbox dialog (Ok with checkbox value)
```csharp
var dialog = new DialogBuilder()
    .WithHeader(DialogLocalization.L("ConfirmHeader"))
    .WithCheckbox(DialogLocalization.L("DoNotAskAgain"), defaultValue: false, interactable: true)
    .WithPrimaryButton(DialogLocalization.L("Ok"))
    .WithSecondaryButton(DialogLocalization.L("Cancel"))
    .OnClose(result =>
    {
        if (result.Result == DialogResult.Ok && result.CheckboxValue == true)
            SavePreference();

        dialog.RemoveFromHierarchy();
    })
    .Build();

rootElement.Add(dialog);
```

Notes
- `L("Key")` is a placeholder helper that returns a `LocalizedString`. The helper now uses `AppConstants.UiToolKitLocalizationTableName` as a default.
- Live progress updates: expose `Dialog.UpdateProgress(value, title)` so callers can update without rebuilding.
- Localization: Since dialogs are short-lived, the `SetLocalizedText` method will be simplified to directly set the text using `LocalizedString.GetLocalizedString()` without subscribing to `StringChanged` events.
- Constants: A new `AppConstants.cs` file will be introduced (e.g., in `Assets/VR_Koni/Scripts/Constants/AppConstants.cs`) to hold application-wide constants like `UiToolKitLocalizationTableName`.
- Immutability: `DialogOptions` and related data structures (`DialogProgress`, `DialogCheckbox`, `DialogCloseResult`) have been updated to use C# `record` types for improved immutability and predictability.