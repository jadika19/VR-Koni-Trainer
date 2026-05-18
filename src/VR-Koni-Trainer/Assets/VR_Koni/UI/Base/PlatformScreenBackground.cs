using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using VR_Koni.Core.Services;

namespace VR_Koni.UI.Base
{
    public static class PlatformScreenBackground
    {
        private const string TargetClass = "platform-screen-bg";
        private const string PanelClass = "panel-background";

        public static void Apply(VisualElement root, IPlatformService platformService)
        {
            if (root == null || platformService == null)
                return;

            PlatformContext platform = platformService.Platform;
            //#if UNITY_EDITOR || DEVELOPMENT_BUILD
            //            platform = PlatformContext.PcWithVr;
            //#endif

            Color32 color = GetColor(platform);
            Debug.Log($"[PlatformScreenBackground] Platform: {platform}, BackgroundColor: #{color.r:X2}{color.g:X2}{color.b:X2}{color.a:X2}");
            var targets = new List<VisualElement>();
            root.Query<VisualElement>(className: TargetClass).ToList(targets);
            root.Query<VisualElement>(className: PanelClass).ToList(targets);

            if (root.ClassListContains(TargetClass) || root.ClassListContains(PanelClass))
                targets.Add(root);

            foreach (VisualElement element in targets)
            {
                element.style.backgroundImage = StyleKeyword.None;
                element.style.backgroundColor = new StyleColor(color);
            }
        }

        private static Color32 GetColor(PlatformContext platform)
        {
            return platform switch
            {
                PlatformContext.Tablet => new Color32(0x2B, 0x2B, 0x2B, 0xFF), // dark gray
                PlatformContext.PcWithVr => new Color32(0x1F, 0x6B, 0x3A, 0xFF), // deep green
                PlatformContext.QuestVr => new Color32(0x1F, 0x4E, 0x8C, 0xFF), // deep blue
                _ => new Color32(0x2B, 0x2B, 0x2B, 0xFF) // dark gray
            };
        }
    }
}
