using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Glasswright.Framework.Rendering
{
    /// <summary>
    /// H · a correção de cor e o brilho sobre a imagem das câmeras da tela. Sem correção não entra nada no quadro.
    /// HTML: o filter do canvas da casa e do palco da bancada (gw102_aplica).
    /// </summary>
    public sealed class ScreenCorrectionFeature : FullScreenPassRendererFeature
    {
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            // O que uma câmera desenha numa textura (a lupa) aparece depois num painel, que já é corrigido.
            if (!ScreenCorrectionGlobals.CorrectsImage || renderingData.cameraData.targetTexture != null) return;
            if (renderingData.cameraData.cameraType != CameraType.Game) return;
            base.AddRenderPasses(renderer, ref renderingData);
        }
    }
}
