using System;
using UnityEngine.Localization;

namespace VR_Koni.UI.Common.Scripts.Components.Dialog
{
    /// <summary>
    /// Configuration for a Dialog instance.
    /// Created by DialogBuilder, consumed by Dialog constructor.
    /// </summary>
    public class DialogOptions
    {
        public LocalizedString Header { get; init; }
        public LocalizedString Description { get; init; }
        public LocalizedString PrimaryButtonText { get; init; }
        public LocalizedString SecondaryButtonText { get; init; }
        public Action<bool> OnClose { get; init; }

        /// <summary>
        /// When true, the dialog is styled as an error notification:
        /// red accent border on the card, warning icon in the header.
        /// </summary>
        public bool IsError { get; init; }
    }
}
