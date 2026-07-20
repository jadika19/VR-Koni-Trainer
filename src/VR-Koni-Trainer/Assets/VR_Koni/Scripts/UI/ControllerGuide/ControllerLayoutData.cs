using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace VR_Koni.UI.ControllerGuide
{
    [CreateAssetMenu(fileName = "ControllerLayoutData", menuName = "VR-Koni/ControllerLayoutData")]
    public class ControllerLayoutData : ScriptableObject
    {
        [SerializeField] private ControllerType controllerType;
        [SerializeField] private Texture2D cleanTexture;
        [SerializeField] private List<LeaderLine> leaderLines = new List<LeaderLine>();
        [SerializeField] private List<ButtonAnchor> anchors = new List<ButtonAnchor>();

        public ControllerType ControllerType => controllerType;

        public Texture2D CleanTexture => cleanTexture;

        public IReadOnlyList<LeaderLine> LeaderLines => leaderLines;

        public IReadOnlyList<ButtonAnchor> Anchors => anchors;

        public bool TryGetAnchor(ControllerButton button, out ButtonAnchor anchor)
        {
            foreach (ButtonAnchor candidate in anchors)
            {
                if (candidate.Button == button)
                {
                    anchor = candidate;
                    return true;
                }
            }

            anchor = default;
            return false;
        }

        [Serializable]
        public struct LeaderLine
        {
            [FormerlySerializedAs("name")] public string Name;

            /// <summary>Start position of the line on the controller texture (0 to 1).</summary>
            [FormerlySerializedAs("startPosition")] public Vector2 StartPosition;

            /// <summary>Normalized length relative to the texture width.</summary>
            [FormerlySerializedAs("length")] public float Length;

            /// <summary>Angle in degrees (0 = right, 90 = up).</summary>
            [FormerlySerializedAs("rotation")] public float Rotation;

            /// <summary>Thickness in pixels.</summary>
            [FormerlySerializedAs("thickness")] public float Thickness;
        }

        [Serializable]
        public struct ButtonAnchor
        {
            [FormerlySerializedAs("button")] public ControllerButton Button;

            /// <summary>Position of the text label on the controller texture (0 to 1).</summary>
            [FormerlySerializedAs("normalizedPosition")] public Vector2 NormalizedPosition;
        }
    }
}
