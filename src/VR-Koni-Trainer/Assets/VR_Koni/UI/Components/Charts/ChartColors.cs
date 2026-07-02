using System;
using UnityEngine;

namespace VR_Koni.UI.Common.Scripts.Components.Charts
{
    public static class ChartColors
    {
        public static readonly Color Red     = new Color(220f / 255f, 20f / 255f, 60f / 255f);   // (0.863f, 0.078f, 0.235f)

        public static readonly Color Cyan    = new Color(0f / 255f, 255f / 255f, 255f / 255f);   // (0f, 1f, 1f)
        public static readonly Color Yellow  = new Color(255f / 255f, 255f / 255f, 0f / 255f);   // (1f, 1f, 0f)
        public static readonly Color Magenta = new Color(255f / 255f, 0f / 255f, 255f / 255f);   // (1f, 0f, 1f)
        public static readonly Color Lime    = new Color(0f / 255f, 200f / 255f, 0f / 255f);     // (0f, 0.784f, 0f)
        public static readonly Color Orange  = new Color(255f / 255f, 100f / 255f, 0f / 255f);   // (1f, 0.392f, 0f)

        // Grayscale fallback colors for series 6-10, descending opacity
        private const float GrayValue = 128f / 255f; // mid-gray; adjust if you want a lighter/darker base tone

        public static readonly Color Gray1 = new Color(GrayValue, GrayValue, GrayValue, 1.00f);
        public static readonly Color Gray2 = new Color(GrayValue, GrayValue, GrayValue, 0.80f);
        public static readonly Color Gray3 = new Color(GrayValue, GrayValue, GrayValue, 0.60f);
        public static readonly Color Gray4 = new Color(GrayValue, GrayValue, GrayValue, 0.40f);
        public static readonly Color Gray5 = new Color(GrayValue, GrayValue, GrayValue, 0.20f);

        private static readonly Color[] colors =
        {
            Red, Cyan, Yellow, Magenta, Lime,   // 1-5: starke Deckkraft, volle Farbsättigung
            Gray1, Gray2, Gray3, Gray4, Gray5      // 6-10: Graustufen, absteigende Deckkraft
        };
        
        public static Color GetColor(int index)
        {
            if (index < 0)
                throw new ArgumentOutOfRangeException(nameof(index), "Index must be non-negative.");

            return colors[index % colors.Length];
        }
    }
}
