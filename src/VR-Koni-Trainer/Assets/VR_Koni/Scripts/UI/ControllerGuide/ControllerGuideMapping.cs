using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;

namespace VR_Koni.UI.ControllerGuide
{
    [CreateAssetMenu(fileName = "ControllerGuideMapping", menuName = "VR-Koni/ControllerGuideMapping")]
    public class ControllerGuideMapping : ScriptableObject
    {
        public List<ActionMapping> mappings = new List<ActionMapping>();

        [Serializable]
        public struct ActionMapping
        {
            public InputActionReference actionReference;
            public LocalizedString label;
        }
    }
}
