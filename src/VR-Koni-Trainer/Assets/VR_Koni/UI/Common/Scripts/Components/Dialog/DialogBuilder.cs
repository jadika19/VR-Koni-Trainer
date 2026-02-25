using System;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;
using VR_Koni.GUI;
using static VR_Koni.UI.Common.Scripts.Helper.LocalizationHelper;

namespace VR_Koni.UI.Common.Scripts.Components.Dialog
{
    /// <summary>
    /// Fluent builder for creating a customizable dialog UI component.
    ///
    /// The resulting dialog includes:
    ///   • Header (localized text)
    ///   • Description (localized text)
    ///   • Primary and secondary buttons (with default “Ok” / “Cancel” labels)
    ///   • An optional content slot for arbitrary <see cref="VisualElement"/>s
    ///     such as checkboxes, progress bars, etc.
    ///   • An error variant that adds a warning icon and applies the
    ///     “dialog--error” USS modifier for red‑accent styling.
    ///
    /// Usage example:
    /// <code>
    /// var dialog = new DialogBuilder()
    ///                  .WithHeader(L("Delete item"))
    ///                  .WithDescription(L("Are you sure you want to delete this item?"))
    ///                  .WithPrimaryButton()
    ///                  .WithSecondaryButton()
    ///                  .AsError()                     // optional
    ///                  .OnClose(result => { /* … */ })
    ///                  .Build();
    /// </code>
    /// </summary>
    public class DialogBuilder
    {
        private LocalizedString header;
        private LocalizedString description;
        private LocalizedString primaryButtonText;
        private LocalizedString secondaryButtonText;
        private Action<bool> onClose;
        private VisualElement content;
        private bool isError;

        public DialogBuilder WithHeader(LocalizedString value)
        {
            header = value;
            return this;
        }

        public DialogBuilder WithHeader(string key, string table)
        {
            header = L(key, table);
            return this;
        }

        // Demo only
        public DialogBuilder WithHeader(string  plainHeader)
        {
            header = L(plainHeader, ProjectConstants.StringTableCommon);
            return this;
        }

        public DialogBuilder WithDescription(string key, string table)
        {
            description = L(key, table);
            return this;
        }
        // Demo only
        public DialogBuilder WithDescription(string plainDescription)
        {
            description = L(plainDescription, ProjectConstants.StringTableCommon);
            return this;
        }

        public DialogBuilder WithDescription(LocalizedString value)
        {
            description = value;
            return this;
        }

        public DialogBuilder WithPrimaryButton(LocalizedString text = null)
        {
            primaryButtonText = text ?? L("Ok", ProjectConstants.StringTableCommon);
            return this;
        }
        
        public DialogBuilder WithPrimaryButton(string key, string table)
        {
            primaryButtonText =  L(key, table);
            return this;
        }
        
        // Demo only
        public DialogBuilder WithPrimaryButton(string plainButton)
        {
            primaryButtonText = L(plainButton, ProjectConstants.StringTableCommon);
            return this;
        }

        public DialogBuilder WithSecondaryButton(LocalizedString text = null)
        {
            secondaryButtonText = text ?? L("Cancel", ProjectConstants.StringTableCommon);
            return this;
        }

        /// <summary>
        /// Additional content like checkbox or progressbar
        /// </summary>
        public DialogBuilder WithContent(VisualElement value)
        {
            content = value;
            return this;
        }

        /// <summary>
        /// Marks this dialog as an error notification.
        /// Adds a warning icon to the header and applies error styling
        /// (red accent border, red icon color) via the "dialog--error" USS modifier.
        /// </summary>
        public DialogBuilder AsError()
        {
            isError = true;
            return this;
        }

        public DialogBuilder OnClose(Action<bool> handler)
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

            primaryButtonText ??= L("Ok", ProjectConstants.StringTableCommon);

            var options = new DialogOptions
            {
                Header = header,
                Description = description,
                PrimaryButtonText = primaryButtonText,
                SecondaryButtonText = secondaryButtonText,
                OnClose = onClose,
                IsError = isError
            };

            return new Dialog(options, content);
        }
    }
}
