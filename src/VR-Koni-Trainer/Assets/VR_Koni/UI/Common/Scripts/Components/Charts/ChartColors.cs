using System;
using UnityEngine;

namespace VR_Koni.UI.Common.Scripts.Components.Charts
{
    public static class ChartColors
    {
        private static readonly Color cyan    = new Color(0f / 255f, 255f / 255f, 255f / 255f); // (0f, 1f, 1f)
        private static readonly Color yellow = new Color(255f / 255f, 255f / 255f, 0f / 255f); // (1f, 1f, 0f)
        private static readonly Color magenta= new Color(255f / 255f, 0f / 255f, 255f / 255f); // (1f, 0f, 1f)
        public static readonly Color Lime   = new Color(0f / 255f, 200f / 255f, 0f / 255f);   // (0f, 1f, 0f)
        public static readonly Color Orange  = new Color(255f / 255f, 100f / 255f, 0f / 255f); // (1f, 0.647f, 0f)
        private static readonly Color[] colors = {cyan, yellow, magenta, Lime, Orange};
        
        public static Color GetColor(int index)
        {
            if (index < 0)
                throw new ArgumentOutOfRangeException(nameof(index), "Index must be non-negative.");

            return colors[index % colors.Length];
        }
    }
}
