using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Bench.Table;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Glasswright.Bench.Rendering
{
    // D13 · as tiras de chumbo do corte de estrutura na mesa: a arte das tiras (a folha de sprites) e a camada das tiras
    // encaixadas (HTML: _atualizarCamadas, camada "chumbo", composta por gwChumboRel/gwGerarChumbo).
    public sealed partial class WindowArtRenderer
    {
        private const int SourceLead = 6;
        private const int LeadHalfPass = 2, LeadReliefPass = 3;

        private static readonly int LeadReliefId = Shader.PropertyToID("_LeadRelief");
        private static readonly int LeadHalfScaleId = Shader.PropertyToID("_LeadHalfScale");

        // HTML: gwGerarChumbo, a sombra (6, 3, 1, ,62) desfocada em meia resolução, blur(max(1, round(1,6q · ,5))), e
        // deslocada (2q, 3q); o realce (255, 250, 236, ,5) onde a tira não cobre ela mesma deslocada
        // (max(1, round(1,1q)), max(1, round(1,5q))).
        private const double LeadShadowBlur = 1.6 * .5, LeadShadowX = 2, LeadShadowY = 3;
        private const double LeadHighlightX = 1.1, LeadHighlightY = 1.5;
        private const double NetworkShineWidth = 2.6; // HTML: _brilhoRede, largura_chumbo · s · 2,6

        /// <summary>
        /// Os sprites das tiras de <paramref name="panels"/> na qualidade <paramref name="quality"/>, com a caixa e o
        /// centro de cada uma. Quem chama é dono da arte.
        /// </summary>
        public LeadStripArt RenderLeadArt(StainedGlass glass, IReadOnlyList<LeadPanel> panels, double quality)
        {
            var texture = RenderLeadStrips(glass, panels, quality, out var sheet);
            var layouts = panels.Select(p => PieceSpriteLayout.ForLines(glass, p.Lines, quality)).ToList();
            var centers = panels.Select(p => TablePieceShape.LeadCenter(p.Lines)).ToList();
            var art = new LeadStripArt(texture, sheet, layouts, centers, quality);
            if (_effect == null) return art;
            // D04 · HTML: ct(i.lit) da tira, a sombra dela erguida na mão.
            var shadow = RenderLeadEffects(art, PieceEffect.LiftShadow, out var shadowSheet);
            return new LeadStripArt(texture, sheet, layouts, centers, quality, shadow, shadowSheet);
        }

        /// <summary>
        /// A camada das tiras encaixadas <paramref name="placed"/> (índices dos painéis), na mesma grade das camadas do
        /// vidro (<see cref="RenderPlacedLayers"/>: J com <see cref="LayerPad"/> de cada lado, min(q, 3) px por px da
        /// mesa), já com o relevo do gwChumboRel: a sombra desfocada em meia resolução e deslocada, a tira e o realce na
        /// borda de cima e da esquerda. Cor pré-multiplicada; quem chama é dono da textura.
        /// </summary>
        public RenderTexture RenderPlacedLead(LeadStripArt lead, StainedGlass glass, IReadOnlyList<int> placed)
        {
            if (_sprites == null) throw new InvalidOperationException("WindowArtStyle sem o shader das peças soltas.");
            var lq = math.min(lead.Quality, MaxLayerQuality);
            var board = TableLayout.Board;
            int size = math.max(1, (int)math.floor((board.z + LayerPad * 2) * lq));
            // HTML: gwGerarChumbo, hw = max(8, w >> 1).
            int half = math.max(8, size >> 1);
            var fit = TableBoardFit.For(glass);

            // As tiras no lugar (HTML: _desenharPeca encaixada, translate(tx, ty), sem giro), levadas à camada:
            // (ponto − (J − pad)) · q.
            var strips = new LooseMesh(1, -(board.x - LayerPad), -(board.y - LayerPad), lq);
            var draws = new List<LooseDraw>(1);
            foreach (var i in placed)
            {
                draws.Clear();
                var center = lead.Centers[i];
                LoosePieceDraws.Add(draws, new LoosePiece(i, fit.ToTable(center), 0, false, true), lead.Layouts[i],
                    center, fit.Scale, lead.Quality, true, default);
                strips.Quad(draws[0], lead.Slot(i), SourceLead);
            }
            var stripMesh = strips.Build();
            var b = new ArtMeshBuilder();
            var fullQuad = b.Add(Rect(0, 0, size, size));
            var halfQuad = b.Add(Rect(0, 0, half, half));
            var quads = b.Build("PlacedLead");

            var output = NewOutput(size, size, $"PlacedLead_{glass.Id}");
            var msaa = RenderTexture.GetTemporary(new RenderTextureDescriptor(size, size,
                GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None) { msaaSamples = _msaa });
            var layer = RenderTexture.GetTemporary(new RenderTextureDescriptor(size, size,
                GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None));
            var halfDesc = new RenderTextureDescriptor(half, half, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None);
            var shadowA = RenderTexture.GetTemporary(halfDesc);
            var shadowB = RenderTexture.GetTemporary(halfDesc);
            foreach (var t in new[] { msaa, layer, shadowA, shadowB }) t.Create();
            var cmd = new CommandBuffer { name = "PlacedLead " + glass.Id };
            try
            {
                // A camada do chumbo (HTML: _camadas.chumbo), pré-multiplicada.
                cmd.SetRenderTarget(msaa);
                cmd.ClearRenderTarget(false, true, Color.clear);
                SetCanvasMatrices(cmd, size, size);
                BindLeadSource(cmd, lead.Texture);
                if (stripMesh.vertexCount > 0) cmd.DrawMesh(stripMesh, Matrix4x4.identity, _sprites, 0, SpritesPass);
                Resolve(cmd, msaa, layer);

                // A sombra: a camada reduzida à metade (drawImage) e desfocada (filter blur).
                cmd.SetRenderTarget(shadowA);
                SetCanvasMatrices(cmd, half, half);
                cmd.SetGlobalTexture(SrcIds[0], layer);
                cmd.SetGlobalVector(SrcSizeIds[0], new Vector4(size, size));
                _props.Clear();
                _props.SetVector(LeadHalfScaleId, new Vector4((float)size / half, (float)size / half));
                cmd.DrawMesh(quads, Matrix4x4.identity, _sprites, halfQuad, LeadHalfPass, _props);
                var blur = (int)math.max(1, math.floor(LeadShadowBlur * lq + .5));
                Blur(cmd, quads, halfQuad, shadowA, shadowB, Vector2.right, blur, half, half);
                Blur(cmd, quads, halfQuad, shadowB, shadowA, Vector2.up, blur, half, half);

                // A sombra deslocada, a camada e o realce (HTML: gwGerarChumbo).
                cmd.SetRenderTarget(output);
                SetCanvasMatrices(cmd, size, size);
                cmd.SetGlobalTexture(SrcIds[0], layer);
                cmd.SetGlobalVector(SrcSizeIds[0], new Vector4(size, size));
                cmd.SetGlobalTexture(SrcIds[1], shadowA);
                cmd.SetGlobalVector(SrcSizeIds[1], new Vector4(half, half));
                _props.Clear();
                _props.SetVector(LeadReliefId, new Vector4((float)(LeadShadowX * lq), (float)(LeadShadowY * lq),
                    (float)math.max(1, math.floor(LeadHighlightX * lq + .5)),
                    (float)math.max(1, math.floor(LeadHighlightY * lq + .5))));
                _props.SetVector(LeadHalfScaleId, new Vector4((float)half / size, (float)half / size));
                cmd.DrawMesh(quads, Matrix4x4.identity, _sprites, fullQuad, LeadReliefPass, _props);
                cmd.GenerateMips(output);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                cmd.Release();
                DestroyObject(stripMesh);
                DestroyObject(quads);
                RenderTexture.ReleaseTemporary(msaa);
                RenderTexture.ReleaseTemporary(layer);
                RenderTexture.ReleaseTemporary(shadowA);
                RenderTexture.ReleaseTemporary(shadowB);
            }
            return output;
        }

        /// <summary>
        /// A máscara do traço do brilho da rede (HTML: _brilhoRede): um caminho só com todas as linhas das tiras de
        /// <paramref name="panels"/>, com 2,6 × a largura do chumbo, junção e ponta redondas, na grade das camadas do
        /// vidro (J com <see cref="LayerPad"/> de cada lado, min(q, 3) px por px da mesa). Cada pixel do traço é
        /// pintado uma vez só, como o stroke do canvas; branco com a cobertura no alfa. O gradiente que anda é do
        /// shader da mesa. Quem chama é dono da textura.
        /// </summary>
        public RenderTexture RenderNetworkShineMask(StainedGlass glass, IReadOnlyList<LeadPanel> panels, double quality)
        {
            var lq = math.min(quality, MaxLayerQuality);
            var board = TableLayout.Board;
            int size = math.max(1, (int)math.floor((board.z + LayerPad * 2) * lq));
            var fit = TableBoardFit.For(glass);
            var origin = new double2(board.x - LayerPad, board.y - LayerPad);
            var lines = panels.SelectMany(p => p.Lines)
                .Select(line => line.Select(q => (fit.ToTable(q) - origin) * lq).ToArray()).ToList();
            // HTML: lineWidth = largura_chumbo · s · 2,6.
            var width = glass.LeadWidth * fit.Scale * NetworkShineWidth * lq;
            var fillsB = new ArtMeshBuilder();
            var strokesB = new ArtMeshBuilder();
            var quad = fillsB.Add(Rect(0, 0, size, size));
            var stroke = strokesB.Add(StrokeGeometry.Capsules(lines, false, width,
                StrokeGeometry.SegmentsFor(width / 2, _maxChordError)));
            var fills = fillsB.Build("NetworkShineRect");
            var strokeMesh = strokesB.Build("NetworkShineStroke");
            var output = NewOutput(size, size, $"NetworkShine_{glass.Id}");
            var target = RenderTexture.GetTemporary(new RenderTextureDescriptor(size, size,
                GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.D24_UNorm_S8_UInt) { msaaSamples = _msaa });
            target.Create();
            var cmd = new CommandBuffer { name = "NetworkShine " + glass.Id };
            try
            {
                cmd.SetRenderTarget(target);
                cmd.ClearRenderTarget(true, true, Color.clear);
                SetCanvasMatrices(cmd, size, size);
                Solid(cmd, fills, quad, SilhouetteFill, Vector4.zero);
                Solid(cmd, fills, quad, SetRegion, Vector4.zero);
                if (!strokesB.IsEmpty(stroke)) Stroke(cmd, strokeMesh, stroke, RegionOnce, Rgba(255, 255, 255, 1));
                Solid(cmd, fills, quad, ClearRegion, Vector4.zero);
                Resolve(cmd, target, output);
                cmd.GenerateMips(output);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                cmd.Release();
                DestroyObject(fills);
                DestroyObject(strokeMesh);
                RenderTexture.ReleaseTemporary(target);
            }
            return output;
        }

        private static void BindLeadSource(CommandBuffer cmd, Texture sheet)
        {
            cmd.SetGlobalTexture(SrcIds[SourceLead], sheet);
            cmd.SetGlobalVector(SrcSizeIds[SourceLead], new Vector4(sheet.width, sheet.height));
        }
    }
}
