using CesiumForUnity;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GangsterNeni
{
    public enum FidelityPreset { Low, High, Showcase }

    public static class Fidelity
    {
        public static FidelityPreset Current = FidelityPreset.Showcase;
        public static void Apply(Cesium3DTileset ts, FidelityPreset p)
        {
            Current = p;
            if (ts)
            {
                ts.maximumScreenSpaceError = p == FidelityPreset.Low ? 24 : p == FidelityPreset.High ? 16 : 10;
                ts.maximumSimultaneousTileLoads = (uint)(p == FidelityPreset.Low ? 12 : 24);
                ts.preloadAncestors = true;
                ts.preloadSiblings = p != FidelityPreset.Low;
                ts.forbidHoles = false;
                ts.loadingDescendantLimit = 20u;
                ts.maximumCachedBytes = 1024L * 1024 * 1024;
                ts.enableFogCulling = true;
                ts.enforceCulledScreenSpaceError = true;
                ts.culledScreenSpaceError = 64;
            }
            var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp)
            {
                urp.renderScale = p == FidelityPreset.Low ? 0.75f : 1f;
                urp.shadowDistance = p == FidelityPreset.Low ? 60 : p == FidelityPreset.High ? 120 : 180;
                urp.msaaSampleCount = p == FidelityPreset.Showcase ? 4 : 1;
            }
            QualitySettings.lodBias = p == FidelityPreset.Low ? 0.7f : 1.5f;
        }
    }
}
