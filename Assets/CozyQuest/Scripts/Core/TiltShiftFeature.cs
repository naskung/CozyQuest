using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace CozyQuest
{
    /// <summary>A miniature's tilt-shift for the storybook look (2026-10-01): the game's view stays sharp across its middle
    /// and softens towards the top and the bottom, as a photograph of a model village does. Drawn before the post effects
    /// (so the grade and bloom fall on it), on the main camera only (not the map, not the editor's views). The blur is the
    /// Tilt shift material's (Shaders/TiltShift.shader); added to the PC renderer by the vale build.</summary>
    public sealed class TiltShiftFeature : ScriptableRendererFeature
    {
        [Tooltip("CozyQuest/Tilt shift.")] public Material material;
        TiltShiftPass pass;

        public override void Create() => pass = new TiltShiftPass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (!material) return;
            Camera camera = renderingData.cameraData.camera;
            if (renderingData.cameraData.cameraType != CameraType.Game || !camera || !camera.CompareTag("MainCamera")) return;
            pass.material = material;
            renderer.EnqueuePass(pass);
        }

        sealed class TiltShiftPass : ScriptableRenderPass
        {
            public Material material;
            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;
                TextureHandle source = resources.activeColorTexture;
                TextureDesc desc = renderGraph.GetTextureDesc(source);
                desc.name = "Tilt shift";
                desc.clearBuffer = false;
                TextureHandle blurred = renderGraph.CreateTexture(desc);
                renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, blurred, material, 0), "Tilt shift");
                resources.cameraColor = blurred;
            }
        }
    }
}
