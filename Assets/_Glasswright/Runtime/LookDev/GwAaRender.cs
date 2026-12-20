using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace Glasswright.LookDev
{
    /// <summary>
    /// Estudo de look · FXAA no fim do compositor (antes do realce e do HUD). Não liga o pós-processamento do URP.
    /// Devolve a textura suavizada, que passa a ser a cor da câmera.
    /// </summary>
    public static class GwAaRender
    {
        private static readonly int IdParams = Shader.PropertyToID("_GwAaParams");
        private static Material _material;
        /// <summary>Shader ligado pelo GwLookDevCompositor (garante inclusão na build); senão, Shader.Find.</summary>
        public static Shader ShaderOverride;
        private sealed class Data { public TextureHandle Src; public Material Material; public Vector4 Params; }

        public static TextureHandle Record(RenderGraph rg, TextureHandle src, TextureDesc desc, Vector4 parameters)
        {
            if (_material == null)
            {
                var shader = ShaderOverride != null ? ShaderOverride : Shader.Find("Hidden/Glasswright/LookDev/GW_FXAA");
                if (shader == null) return src;
                _material = CoreUtils.CreateEngineMaterial(shader);
            }
            desc.name = "GW_AA"; desc.clearBuffer = false;
            var dst = rg.CreateTexture(desc);
            using (var b = rg.AddRasterRenderPass<Data>("GW · Antisserrilhado (FXAA)", out var d))
            {
                d.Src = src; d.Material = _material; d.Params = parameters;
                b.UseTexture(src);
                b.SetRenderAttachment(dst, 0, AccessFlags.Write);
                b.SetRenderFunc((Data x, RasterGraphContext ctx) =>
                {
                    x.Material.SetVector(IdParams, x.Params);
                    Blitter.BlitTexture(ctx.cmd, x.Src, new Vector4(1, 1, 0, 0), x.Material, 0);
                });
            }
            return dst;
        }
    }
}
