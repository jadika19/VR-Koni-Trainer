using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Serialization;

namespace VR_Koni.UI.ControllerGuide
{
    [CreateAssetMenu(fileName = "ControllerGuideMapping", menuName = "VR-Koni/ControllerGuideMapping")]
    public class ControllerGuideMapping : ScriptableObject
    {
        [SerializeField] private List<ActionMapping> mappings = new List<ActionMapping>();

        public IReadOnlyList<ActionMapping> Mappings => mappings;

        [Serializable]
        public struct ActionMapping
        {
            [FormerlySerializedAs("actionReference")] public InputActionReference ActionReference;
            [FormerlySerializedAs("label")] public LocalizedString Label;
        }
    }
}
