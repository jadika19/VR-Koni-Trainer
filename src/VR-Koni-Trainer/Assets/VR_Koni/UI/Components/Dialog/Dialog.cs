using System;
using UnityEngine.Localization;
using UnityEngine.UIElements;
using VR_Koni.UI.Common.Scripts.Components.Dialog;

namespace VR_Koni.UI.Components.Dialog
{
    /// <summary>
    /// Dialog frame with header, description, content slot, and buttons.
    /// The content slot can hold arbitrary VisualElements (e.g., ProgressContent, CheckboxContent).
    ///
    /// Error variant:
    ///   Activated via DialogOptions.IsError. Adds the modifier class "dialog--error"
    ///   to the Card element and displays a warning icon in the header.
    ///   All styling is handled entirely through USS.
    /// </summary>
    public class Dialog : VisualElement
    {
        private static readonly string ussClassName = "dialog";
        private static readonly string cardClassName = "dialog__card";
        private static readonly string cardErrorModifier = "dialog--error";
        private static readonly string headerRowClassName = "dialog__header-row";
        private static readonly string headerIconClassName = "dialog__header-icon";
        private static readonly string headerClassName = "dialog__header";
        private static readonly string contentClassName = "dialog__content";
        private static readonly string descriptionClassName = "dialog__description";
        private static readonly string buttonsContainerClassName = "dialog__buttons";
        private static readonly string buttonsClassName = "button";

        private static readonly string primaryButtonClassName = "button-blue";
        private static readonly string secondaryButtonClassName = "button-orange";


        private readonly Button primaryButton;
        private readonly Button secondaryButton;

        private readonly Action<bool> onClose;

        public Dialog(DialogOptions options, VisualElement content = null)
        {
            // Overlay — Position and Size defined in dialog.uss
            AddToClassList(ussClassName);
            pickingMode = PickingMode.Position;

            // Card-Wrapper — holds Header, Content and Buttons
            VisualElement card = new ();
            card.AddToClassList(cardClassName);

            if (options.IsError)
                card.AddToClassList(cardErrorModifier);

            // Header row — flex container for icon + label
            VisualElement headerRow = new ();
            headerRow.AddToClassList(headerRowClassName);
            card.Add(headerRow);

            // Error icon (only visible when dialog--error is set, controlled via USS)
            Label headerIcon = new ("\u26A0"); // ⚠ Unicode warning sign
            headerIcon.AddToClassList(headerIconClassName);
            headerRow.Add(headerIcon);

            // Header label
            Label headerLabel1 = new();
            headerLabel1.AddToClassList(headerClassName);
            SetLocalizedText(headerLabel1, options.Header);
            headerRow.Add(headerLabel1);

            // Content
            VisualElement contentContainer1 = new();
            contentContainer1.AddToClassList(contentClassName);
            card.Add(contentContainer1);

            TextElement description = new ();
            description.AddToClassList(descriptionClassName);
            if (options.Description != null)
                SetLocalizedText(description, options.Description);
            else if (!string.IsNullOrEmpty(options.RawDescription))
                description.text = options.RawDescription;
            contentContainer1.Add(description);

            if (content != null)
                contentContainer1.Add(content);

            // Buttons
            VisualElement buttonsContainer = new ();
            buttonsContainer.AddToClassList(buttonsContainerClassName);
            card.Add(buttonsContainer);

            primaryButton = new Button();
            primaryButton.AddToClassList(buttonsClassName);
            primaryButton.AddToClassList(primaryButtonClassName);
            SetLocalizedText(primaryButton, options.PrimaryButtonText);
            primaryButton.clicked += () => Close(true);
            buttonsContainer.Add(primaryButton);

            if (options.SecondaryButtonText != null)
            {
                secondaryButton = new Button();
                secondaryButton.AddToClassList(buttonsClassName);
                secondaryButton.AddToClassList(secondaryButtonClassName);
                SetLocalizedText(secondaryButton, options.SecondaryButtonText);
                secondaryButton.clicked += () => Close(false);
                buttonsContainer.Add(secondaryButton);
            }

            Add(card);
            onClose = options.OnClose;
        }

        /// <summary>
        /// Enable/Disable Primary Button
        /// </summary>
        public void SetPrimaryButtonEnabled(bool enabled)
        {
            primaryButton.SetEnabled(enabled);
        }

        /// <summary>
        /// Enable/Disable Secondary Button.
        /// </summary>
        public void SetSecondaryButtonEnabled(bool enabled)
        {
            secondaryButton?.SetEnabled(enabled);
        }

        private void Close(bool confirmed)
        {
            onClose?.Invoke(confirmed);
            RemoveFromHierarchy();
        }

        private static void SetLocalizedText(TextElement element, LocalizedString text)
        {
            if (text != null)
                element.text = text.GetLocalizedString();
        }
    }
}
