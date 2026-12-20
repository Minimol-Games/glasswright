using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Glasswright.LookDev
{
    /// <summary>
    /// M04 (estudo de look) · compositor "Contorno • gravura" do Blender em Render Graph.
    /// 1) AOV HP_Tinta (pass "GW_HPTinta" do GW_Guache, com oclusão pelos demais opacos);
    /// 2) A: luz de manhã + contorno sépia; 3) bloom em cadeia de mips sobre A;
    /// 4) B: tinta de noz, traço a nanquim, massas de sombra, névoa, exposição e AgX.
    /// O resultado vira a nova cor da câmera (antes do pós-processamento da URP, que fica desligado nas câmeras de estudo).
    /// </summary>
    public sealed class GwCompositorPass : ScriptableRenderPass
    {
        private const int PassAovDepth = 0, PassA = 1, PassPrefilter = 2, PassDown = 3, PassUp = 4, PassB = 5;
        private const int MaxBloomLevels = 10;
        private static readonly ShaderTagId AovTag = new ShaderTagId("GW_HPTinta");
        private static readonly List<ShaderTagId> OpaqueTags = new List<ShaderTagId>
            { new ShaderTagId("UniversalForward"), new ShaderTagId("UniversalForwardOnly"), new ShaderTagId("SRPDefaultUnlit") };

        private static readonly int IdDepth = Shader.PropertyToID("_GW_Depth"), IdNormals = Shader.PropertyToID("_GW_Normals"),
            IdAov = Shader.PropertyToID("_GW_Aov"), IdOrig = Shader.PropertyToID("_GW_Orig"), IdBloom = Shader.PropertyToID("_GW_Bloom"),
            IdLut = Shader.PropertyToID("_GW_Lut"), IdSize = Shader.PropertyToID("_GW_Size"), IdPx = Shader.PropertyToID("_GW_Px"),
            IdEdge = Shader.PropertyToID("_GW_Edge"), IdEdge2 = Shader.PropertyToID("_GW_Edge2"), IdSepia = Shader.PropertyToID("_GW_Sepia"),
            IdMorning = Shader.PropertyToID("_GW_Morning"), IdWalnut = Shader.PropertyToID("_GW_Walnut"), IdInk = Shader.PropertyToID("_GW_Ink"),
            IdInkOn = Shader.PropertyToID("_GW_InkOn"), IdShadow = Shader.PropertyToID("_GW_Shadow"), IdShadowCol = Shader.PropertyToID("_GW_ShadowCol"),
            IdPlum = Shader.PropertyToID("_GW_Plum"), IdFog = Shader.PropertyToID("_GW_Fog"), IdFogCol = Shader.PropertyToID("_GW_FogCol"),
            IdBloom1 = Shader.PropertyToID("_GW_Bloom1"), IdBloom2 = Shader.PropertyToID("_GW_Bloom2"), IdBloomTint = Shader.PropertyToID("_GW_BloomTint"),
            IdTone = Shader.PropertyToID("_GW_Tone"), IdBloomTexel = Shader.PropertyToID("_GW_BloomTexel");

        // Faixa do LUT do AgX em stops em torno de 0,18 (gerado por b35_lut_agx.py)
        public const float LutLogMin = -12.5f, LutLogMax = 6.5f;

        private readonly Material _material;
        private readonly Texture3D _lut;

        public GwCompositorPass(Material material, Texture3D lut)
        {
            _material = material; _lut = lut;
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture = true;
            ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
        }

        private sealed class AovData { public RendererListHandle All, Gw; }
        private sealed class FullData
        {
            public Material Material; public int Pass; public TextureHandle Source; public Vector4 Texel;
            public TextureHandle Orig, Aov, Depth, Normals, Bloom; public bool BindInputs, BindBloom;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var vol = VolumeManager.instance.stack.GetComponent<GwCompositorVolume>();
            if (vol == null || !vol.ativo.value || _material == null) return;
            var res = frameData.Get<UniversalResourceData>();
            if (res.isActiveTargetBackBuffer) return;
            var cam = frameData.Get<UniversalCameraData>();
            var rd = frameData.Get<UniversalRenderingData>();
            var ld = frameData.Get<UniversalLightData>();
            TextureHandle color = res.activeColorTexture, depth = res.cameraDepthTexture, normals = res.cameraNormalsTexture;
            if (!color.IsValid() || !depth.IsValid() || !normals.IsValid()) return;

            TextureDesc cdesc = renderGraph.GetTextureDesc(color);
            int w = cdesc.width, h = cdesc.height;
            int levels = Mathf.Clamp(Mathf.RoundToInt(vol.bloomTamanho.value * Mathf.Log(Mathf.Min(w, h), 2f)), 1, MaxBloomLevels);
            SetMaterial(vol, w, h, levels);

            // 1) AOV HP_Tinta: opacos escrevem 0 e profundidade; depois os GW_Guache escrevem a cor constante do material
            var aov = renderGraph.CreateTexture(new TextureDesc(w, h) { format = GraphicsFormat.R8G8B8A8_UNorm, clearBuffer = true, clearColor = Color.clear, name = "GW_HPTinta" });
            var aovDepth = renderGraph.CreateTexture(new TextureDesc(w, h) { depthBufferBits = DepthBits.Depth32, clearBuffer = true, name = "GW_HPTinta_Profundidade" });
            using (var b = renderGraph.AddRasterRenderPass<AovData>("GW · HP_Tinta (AOV)", out var d))
            {
                var filter = new FilteringSettings(RenderQueueRange.opaque, cam.camera.cullingMask);
                var dsAll = RenderingUtils.CreateDrawingSettings(OpaqueTags, rd, cam, ld, cam.defaultOpaqueSortFlags);
                dsAll.overrideMaterial = _material; dsAll.overrideMaterialPassIndex = PassAovDepth;
                d.All = renderGraph.CreateRendererList(new RendererListParams(rd.cullResults, dsAll, filter));
                var dsGw = RenderingUtils.CreateDrawingSettings(AovTag, rd, cam, ld, cam.defaultOpaqueSortFlags);
                d.Gw = renderGraph.CreateRendererList(new RendererListParams(rd.cullResults, dsGw, filter));
                b.UseRendererList(d.All); b.UseRendererList(d.Gw);
                b.SetRenderAttachment(aov, 0, AccessFlags.Write);
                b.SetRenderAttachmentDepth(aovDepth, AccessFlags.Write);
                b.SetRenderFunc((AovData x, RasterGraphContext ctx) => { ctx.cmd.DrawRendererList(x.All); ctx.cmd.DrawRendererList(x.Gw); });
            }

            // 2) A: luz de manhã + contorno sépia (alfa = peso do contorno)
            var aDesc = new TextureDesc(w, h) { format = GraphicsFormat.R16G16B16A16_SFloat, name = "GW_Composto_A" };
            var texA = renderGraph.CreateTexture(aDesc);
            Full(renderGraph, "GW · Contorno", PassA, TextureHandle.nullHandle, texA, Vector4.zero, color, aov, depth, normals, TextureHandle.nullHandle, false);

            // 3) Bloom sobre A
            TextureHandle bloom = TextureHandle.nullHandle;
            if (vol.bloomAtivo.value)
            {
                var lv = new TextureHandle[levels]; var sz = new Vector2Int[levels];
                int lw = Mathf.Max(1, w / 2), lh = Mathf.Max(1, h / 2);
                for (int i = 0; i < levels; i++)
                {
                    sz[i] = new Vector2Int(lw, lh);
                    lv[i] = renderGraph.CreateTexture(new TextureDesc(lw, lh) { format = GraphicsFormat.B10G11R11_UFloatPack32, filterMode = FilterMode.Bilinear, name = "GW_Bloom_" + i });
                    lw = Mathf.Max(1, lw / 2); lh = Mathf.Max(1, lh / 2);
                }
                Full(renderGraph, "GW · Bloom pré-filtro", PassPrefilter, texA, lv[0], new Vector4(1f / w, 1f / h), default, default, default, default, default, false);
                for (int i = 1; i < levels; i++)
                    Full(renderGraph, "GW · Bloom ↓" + i, PassDown, lv[i - 1], lv[i], new Vector4(1f / sz[i - 1].x, 1f / sz[i - 1].y), default, default, default, default, default, false);
                for (int i = levels - 2; i >= 0; i--)
                    Full(renderGraph, "GW · Bloom ↑" + i, PassUp, lv[i + 1], lv[i], new Vector4(1f / sz[i + 1].x, 1f / sz[i + 1].y), default, default, default, default, default, false, true);
                bloom = lv[0];
            }

            // 4) B: resto da cadeia; o resultado vira a cor da câmera
            var outDesc = cdesc; outDesc.name = "GW_Composto"; outDesc.clearBuffer = false;
            var dst = renderGraph.CreateTexture(outDesc);
            Full(renderGraph, "GW · Nanquim, sombras, névoa e AgX", PassB, texA, dst, Vector4.zero, color, aov, depth, default, bloom, bloom.IsValid());
            // Antisserrilhado de estudo (decisão do Mauricio): FXAA sobre o resultado final, antes do realce e do HUD.
            if (vol.aaAtivo.value) dst = GwAaRender.Record(renderGraph, dst, outDesc, new Vector4(vol.aaLimiar.value, 0.0312f, vol.aaSubpixel.value, 0f));
            res.cameraColor = dst;

            // M06.6 · realce branco de estudo: depois do bloom e antes do HUD; sem estudo ativo não faz nada.
            GwHighlightRender.Record(renderGraph, dst, res.activeDepthTexture, cam.camera, w, h);
        }

        private void Full(RenderGraph rg, string name, int pass, TextureHandle src, TextureHandle dst, Vector4 texel,
            TextureHandle orig, TextureHandle aov, TextureHandle depth, TextureHandle normals, TextureHandle bloom, bool bindBloom, bool additive = false)
        {
            using (var b = rg.AddRasterRenderPass<FullData>(name, out var d))
            {
                d.Material = _material; d.Pass = pass; d.Source = src; d.Texel = texel;
                d.Orig = orig; d.Aov = aov; d.Depth = depth; d.Normals = normals; d.Bloom = bloom;
                d.BindInputs = orig.IsValid(); d.BindBloom = bindBloom;
                if (src.IsValid()) b.UseTexture(src);
                if (orig.IsValid()) b.UseTexture(orig);
                if (aov.IsValid()) b.UseTexture(aov);
                if (depth.IsValid()) b.UseTexture(depth);
                if (normals.IsValid()) b.UseTexture(normals);
                if (bindBloom) b.UseTexture(bloom);
                b.SetRenderAttachment(dst, 0, additive ? AccessFlags.ReadWrite : AccessFlags.Write);
                b.AllowGlobalStateModification(true);
                b.SetRenderFunc((FullData x, RasterGraphContext ctx) =>
                {
                    ctx.cmd.SetGlobalVector(IdBloomTexel, x.Texel);
                    if (x.BindInputs)
                    {
                        ctx.cmd.SetGlobalTexture(IdOrig, x.Orig);
                        ctx.cmd.SetGlobalTexture(IdAov, x.Aov);
                        ctx.cmd.SetGlobalTexture(IdDepth, x.Depth);
                        if (x.Normals.IsValid()) ctx.cmd.SetGlobalTexture(IdNormals, x.Normals);
                    }
                    if (x.BindBloom) ctx.cmd.SetGlobalTexture(IdBloom, x.Bloom);
                    if (x.Source.IsValid()) Blitter.BlitTexture(ctx.cmd, x.Source, new Vector4(1, 1, 0, 0), x.Material, x.Pass);
                    else Blitter.BlitTexture(ctx.cmd, new Vector4(1, 1, 0, 0), x.Material, x.Pass);
                });
            }
        }

        private void SetMaterial(GwCompositorVolume v, int w, int h, int levels)
        {
            var m = _material;
            m.SetTexture(IdLut, _lut);
            m.SetVector(IdSize, new Vector4(w, h, 1f / w, 1f / h));
            m.SetFloat(IdPx, h / Mathf.Max(1f, v.alturaReferencia.value));
            m.SetVector(IdEdge, new Vector4(v.limiarProfundidade.value, v.pesoSilhuetas.value, v.limiarNormais.value, v.pesoQuinas.value));
            m.SetVector(IdEdge2, new Vector4(v.limiteQuinas.value, v.forcaTraco.value, v.hpPesoPorPeca.value, v.contornoAtivo.value ? 1f : 0f));
            m.SetVector(IdSepia, Lin(v.corSepia.value)); m.SetVector(IdMorning, Lin(v.luzDeManha.value)); m.SetVector(IdWalnut, Lin(v.tintaDeNoz.value));
            var ink = Lin(v.corNanquim.value); ink.w = v.tracoIntensidade.value; m.SetVector(IdInk, ink);
            m.SetVector(IdInkOn, new Vector4(v.tracoAtivo.value ? 1f : 0f, v.tracoAmostrasFixas.value ? 1f : 0f, 0, 0));
            m.SetVector(IdShadow, new Vector4(v.sombraFaixaA.value, v.sombraFaixaB.value, v.sombraMistura.value, v.sombraAtiva.value ? 1f : 0f));
            m.SetVector(IdShadowCol, Lin(v.sombraCor.value)); m.SetVector(IdPlum, Lin(v.sombraAmeixa.value));
            m.SetVector(IdFog, new Vector4(v.nevoaInicio.value, Mathf.Max(1e-4f, v.nevoaAlcance.value), v.nevoaForca.value, v.nevoaAtiva.value ? 1f : 0f));
            m.SetVector(IdFogCol, Lin(v.nevoaCor.value));
            m.SetVector(IdBloom1, new Vector4(v.bloomLimiar.value, v.bloomSuavidade.value, v.bloomMaximo.value, v.bloomForca.value));
            m.SetVector(IdBloom2, new Vector4(v.bloomSaturacao.value, v.bloomAtivo.value ? 1f : 0f, levels, 0));
            m.SetVector(IdBloomTint, Lin(v.bloomTinta.value));
            m.SetVector(IdTone, new Vector4(v.exposicao.value, v.agx.value && _lut != null ? 1f : 0f, LutLogMin, LutLogMax));
        }

        // As cores do Volume guardam os valores lineares do Blender diretamente (sem conversão de espaço de cor).
        private static Vector4 Lin(Color c) => new Vector4(c.r, c.g, c.b, 1f);
    }
}
