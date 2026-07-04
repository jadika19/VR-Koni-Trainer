using System;
using System.Collections.Generic;
using UnityEngine;

namespace VR_Koni.UI.ControllerGuide
{
    [CreateAssetMenu(fileName = "ControllerLayoutData", menuName = "VR-Koni/ControllerLayoutData")]
    public class ControllerLayoutData : ScriptableObject
    {
        public ControllerType controllerType;
        public Texture2D cleanTexture;
        
        public List<LeaderLine> leaderLines = new List<LeaderLine>();
        public List<ButtonAnchor> anchors = new List<ButtonAnchor>();

        [Serializable]
        public struct LeaderLine
        {
            public string name;                 // Name of the line (e.g. "Linie 1")
            public Vector2 startPosition;       // Start position of the line on the controller (0 to 1)
            public float length;                // Normalized length (relative to texture width)
            public float rotation;              // Angle in degrees (0 = right, 90 = up, etc.)
            public float thickness;             // Thickness in pixels (e.g. 2)
        }

        [Serializable]
        public struct ButtonAnchor
        {
            public ControllerButton button;     // The controller button
            public Vector2 normalizedPosition;  // Position of the text label (0 to 1)
        }
    }
}
