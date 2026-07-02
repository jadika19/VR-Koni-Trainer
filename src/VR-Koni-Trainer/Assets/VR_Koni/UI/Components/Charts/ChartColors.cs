using System;
using UnityEngine;

namespace VR_Koni.UI.Common.Scripts.Components.Charts
{
    public static class ChartColors
    {
        public static readonly Color Red     = new (220f / 255f, 20f / 255f, 60f / 255f);   // (0.863f, 0.078f, 0.235f)

        private static readonly Color cyan    = new (0f / 255f, 255f / 255f, 255f / 255f);   // (0f, 1f, 1f)
        public static readonly Color Yellow  = new (255f / 255f, 255f / 255f, 0f / 255f);   // (1f, 1f, 0f)
        public static readonly Color Magenta = new (255f / 255f, 0f / 255f, 255f / 255f);   // (1f, 0f, 1f)
        public static readonly Color Lime    = new (0f / 255f, 200f / 255f, 0f / 255f);     // (0f, 0.784f, 0f)
        public static readonly Color Orange  = new (255f / 255f, 100f / 255f, 0f / 255f);   // (1f, 0.392f, 0f)

        // Grayscale fallback colors for series 6-10, descending opacity
        private const float GRAY_VALUE = 128f / 255f; // mid-gray; adjust if you want a lighter/darker base tone

        private static readonly Color gray1 = new (GRAY_VALUE, GRAY_VALUE, GRAY_VALUE, 1.00f);
        private static readonly Color gray2 = new (GRAY_VALUE, GRAY_VALUE, GRAY_VALUE, 0.80f);
        private static readonly Color gray3 = new (GRAY_VALUE, GRAY_VALUE, GRAY_VALUE, 0.60f);
        private static readonly Color gray4 = new (GRAY_VALUE, GRAY_VALUE, GRAY_VALUE, 0.40f);
        private static readonly Color gray5 = new (GRAY_VALUE, GRAY_VALUE, GRAY_VALUE, 0.20f);

        private static readonly Color[] colors =
        {
            Red, cyan, Yellow, Magenta, Lime,   // 1-5: starke Deckkraft, volle Farbsättigung
            gray1, gray2, gray3, gray4, gray5      // 6-10: Graustufen, absteigende Deckkraft
        };
        
        public static Color GetColor(int index)
        {
            if (index < 0)
                throw new ArgumentOutOfRangeException(nameof(index), "Index must be non-negative.");

            return colors[index % colors.Length];
        }
    }
}
