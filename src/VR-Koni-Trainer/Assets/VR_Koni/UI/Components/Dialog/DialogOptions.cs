using System;
using UnityEngine.Localization;
using VR_Koni.UI.Base;

namespace VR_Koni.UI.Components.Dialog
{
    /// <summary>
    /// Configuration for a Dialog instance.
    /// Created by DialogBuilder, consumed by Dialog constructor.
    /// </summary>
    public class DialogOptions
    {
        public LocalizedString Header { get;  set; }
        public LocalizedString Description { get;  set; }
        public LocalizedString PrimaryButtonText { get;  set;}
        public LocalizedString SecondaryButtonText { get;  set; }
        public Action<bool> OnClose { get;  set; }

        /// <summary>
        /// When true, the dialog is styled as an error notification:
        /// red accent border on the card, warning icon in the header.
        /// </summary>
        public bool IsError { get;  set; }
        
        /// <summary>
        /// A non-localized description to display if Description is null.
        /// </summary>
        public string RawDescription { get; set; }
    }
}
