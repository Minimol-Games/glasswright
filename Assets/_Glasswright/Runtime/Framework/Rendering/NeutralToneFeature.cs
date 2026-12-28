using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Glasswright.Framework.Rendering
{
    /// <summary>
    /// C04 · o tom final da casa 3D, antes da correção de cor. HTML: Di.toneMapping = NeutralToneMapping, exposição 1, e a
    /// vinheta #gwViw. Só nas câmeras com <see cref="NeutralToneCamera"/>.
    /// </summary>
    public sealed class NeutralToneFeature : FullScreenPassRendererFeature
    {
        private static readonly int VignetteId = Shader.PropertyToID("_GwVignette");

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (!renderingData.cameraData.camera.TryGetComponent<NeutralToneCamera>(out var tone) || !tone.enabled) return;
            Shader.SetGlobalFloat(VignetteId, tone.Vignette ? 1 : 0);
            base.AddRenderPasses(renderer, ref renderingData);
        }
    }
}
