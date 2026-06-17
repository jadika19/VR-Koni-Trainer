using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VContainer.Unity;
using VR_Koni.Core.Services;

namespace VR_Koni.Scopes
{
    /// <summary>
    /// Tablet-only (<see cref="RuntimeScenario.TabletOnly"/>) display tuning, applied once at startup:
    ///  • Lowers the URP render scale
    ///  • Raises the frame-rate cap to 60 — Unity's mobile default is 30
    /// </summary>
    public sealed class TabletDisplayConfigurator : IInitializable
    {
        private const float TABLET_RENDER_SCALE = 0.8f;
        private const int TABLET_TARGET_FRAME_RATE = 60;

        private readonly IPlatformService platformService;

        public TabletDisplayConfigurator(IPlatformService platformService)
        {
            this.platformService = platformService;
        }

        public void Initialize()
        {
            if (platformService.Scenario != RuntimeScenario.TabletOnly)
                return;

            ApplyFrameRate();
            ApplyRenderScale();
        }

        private static void ApplyFrameRate()
        {
            //vSync must be off, otherwise Unity ignores targetFrameRate and caps to refreshRate / vSyncCount.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TABLET_TARGET_FRAME_RATE;
            Debug.Log($"[TabletDisplayConfigurator] Tablet target frame rate set to {TABLET_TARGET_FRAME_RATE}.");
        }

        private static void ApplyRenderScale()
        {
            var active = (QualitySettings.renderPipeline
                          ?? GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
            if (active == null)
            {
                Debug.LogWarning("[TabletDisplayConfigurator] No active URP asset; render scale not changed.");
                return;
            }
            
            var tabletAsset = Object.Instantiate(active);
            tabletAsset.renderScale = TABLET_RENDER_SCALE;
            QualitySettings.renderPipeline = tabletAsset;

            Debug.Log($"[TabletDisplayConfigurator] Tablet render scale set to {TABLET_RENDER_SCALE}.");
        }
    }
}
