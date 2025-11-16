using System;
using UnityEngine;

namespace VR_Koni.UI.Common.Scripts.Components.Charts
{
    public static class ChartColors
    {
        public static readonly Color Cyan    = new Color(0f / 255f, 255f / 255f, 255f / 255f);   // (0f, 1f, 1f)
        public static readonly Color Yellow  = new Color(255f / 255f, 255f / 255f, 0f / 255f);   // (1f, 1f, 0f)
        public static readonly Color Magenta = new Color(255f / 255f, 0f / 255f, 255f / 255f);   // (1f, 0f, 1f)
        public static readonly Color Lime    = new Color(0f / 255f, 200f / 255f, 0f / 255f);     // (0f, 0.784f, 0f)
        public static readonly Color Orange  = new Color(255f / 255f, 100f / 255f, 0f / 255f);   // (1f, 0.392f, 0f)
        public static readonly Color Red     = new Color(220f / 255f, 20f / 255f, 60f / 255f);   // (0.863f, 0.078f, 0.235f)

        private static readonly Color[] colors = {Cyan, Yellow, Magenta, Lime, Orange, Red};
        
        public static Color GetColor(int index)
        {
            if (index < 0)
                throw new ArgumentOutOfRangeException(nameof(index), "Index must be non-negative.");

            return colors[index % colors.Length];
        }
    }
}
