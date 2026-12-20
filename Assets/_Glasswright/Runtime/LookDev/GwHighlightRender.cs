using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace Glasswright.LookDev
{
    /// <summary>
    /// M06.6 · passes do realce branco, chamados no fim do compositor de estudo. Sem estudo ativo, não faz nada.
    /// </summary>
    public static class GwHighlightRender
    {
        private static readonly int IdFade = Shader.PropertyToID("_GwHlFade");
        private static readonly int IdParams = Shader.PropertyToID("_GwHlParams");
        private static Material _material;
        /// <summary>Shader ligado pelo GwLookDevCompositor (garante inclusão na build); senão, Shader.Find.</summary>
        public static Shader ShaderOverride;

        /// <summary>Diagnóstico do estudo: por que o último quadro não desenhou (vazio = desenhou).</summary>
        public static string LastSkip { get; private set; } = "nunca chamado";

        private sealed class MaskData { public GwHighlightStudy Study; public Material Material; }
        private sealed class CompositeData { public TextureHandle Mask; public Material Material; public Vector4 Params; }

        public static void Record(RenderGraph rg, TextureHandle color, TextureHandle depth, Camera camera, int width, int height)
        {
            var study = GwHighlightStudy.Active;
            LastSkip = study == null ? "sem estudo" : !study.HasWork(camera) ? "sem trabalho: " + camera.name : !color.IsValid() ? "cor inválida" : !depth.IsValid() ? "profundidade inválida" : "";
            if (LastSkip.Length > 0) return;
            if (_material == null)
            {
                var shader = ShaderOverride != null ? ShaderOverride : Shader.Find("Hidden/Glasswright/LookDev/GW_RealceBranco");
                if (shader == null) return;
                _material = CoreUtils.CreateEngineMaterial(shader);
            }

            var mask = rg.CreateTexture(new TextureDesc(width, height)
                { format = GraphicsFormat.R8_UNorm, clearBuffer = true, clearColor = Color.clear, name = "GW_Realce_Mascara" });
            using (var b = rg.AddRasterRenderPass<MaskData>("GW · Realce (máscara)", out var d))
            {
                d.Study = study; d.Material = _material;
                b.SetRenderAttachment(mask, 0, AccessFlags.Write);
                b.SetRenderAttachmentDepth(depth, AccessFlags.Read);
                b.AllowPassCulling(false);
                b.AllowGlobalStateModification(true);
                b.SetRenderFunc((MaskData x, RasterGraphContext ctx) =>
                {
                    var items = x.Study.Items;
                    for (var i = 0; i < items.Count; i++)
                    {
                        var it = items[i];
                        if (it.Renderer == null) continue;
                        ctx.cmd.SetGlobalFloat(IdFade, it.Fade);
                        for (var s = 0; s < it.SubMeshes; s++) ctx.cmd.DrawRenderer(it.Renderer, x.Material, s, 0);
                    }
                });
            }

            using (var b = rg.AddRasterRenderPass<CompositeData>("GW · Realce (composição)", out var d))
            {
                d.Mask = mask; d.Material = _material;
                d.Params = new Vector4(study.WidthPx * height / 1080f, study.OutlineOpacity, study.FillOpacity, 0f);
                b.UseTexture(mask);
                b.SetRenderAttachment(color, 0, AccessFlags.ReadWrite);
                b.AllowPassCulling(false);
                b.SetRenderFunc((CompositeData x, RasterGraphContext ctx) =>
                {
                    x.Material.SetVector(IdParams, x.Params);
                    Blitter.BlitTexture(ctx.cmd, x.Mask, new Vector4(1, 1, 0, 0), x.Material, 1);
                });
            }
        }
    }
}
