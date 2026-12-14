using System;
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
    public sealed partial class WindowArtRenderer
    {
        /// <summary>
        /// D06 · o canvas da rede acesa no fim da solda (HTML: _canvasJuntas): o tabuleiro com
        /// <see cref="SolderNetwork.Pad"/> px de margem, a <paramref name="q"/> px por px da mesa, com o contorno de cada
        /// região e a silhueta traçados duas vezes, junção e ponta redondas: o brilho largo desfocado
        /// <see cref="SolderNetwork.Blur"/> px do canvas e, por cima, o fio claro. Cada traço pinta cada pixel uma vez,
        /// como o stroke do canvas. Cor pré-multiplicada, em bytes sRGB. Quem chama é dono da textura.
        /// </summary>
        public RenderTexture RenderSolderNetwork(StainedGlass glass, double q)
        {
            if (_effect == null) throw new InvalidOperationException("WindowArtStyle sem o shader dos efeitos.");
            var size = SolderNetwork.CanvasSize(q);
            int w = size.x, h = size.y;
            var origin = TableLayout.Board.xy - SolderNetwork.Pad;
            var paths = SolderNetwork.Paths(glass).Select(p => p.Select(x => (x - origin) * q).ToArray()).ToList();
            double glow = SolderNetwork.GlowWidth(glass) * q, line = SolderNetwork.LineWidth(glass) * q;

            var fillsB = new ArtMeshBuilder();
            var strokesB = new ArtMeshBuilder();
            var quad = fillsB.Add(Rect(0, 0, w, h));
            var glowStroke = strokesB.Add(StrokeGeometry.Capsules(paths, true, glow,
                StrokeGeometry.SegmentsFor(glow / 2, _maxChordError)));
            var lineStroke = strokesB.Add(StrokeGeometry.Capsules(paths, true, line,
                StrokeGeometry.SegmentsFor(line / 2, _maxChordError)));
            var fills = fillsB.Build("SolderNetworkRect");
            var strokes = strokesB.Build("SolderNetworkStroke");
            var output = NewOutput(w, h, $"SolderNetwork_{glass.Id}");
            var target = RenderTexture.GetTemporary(new RenderTextureDescriptor(w, h, GraphicsFormat.R8G8B8A8_UNorm,
                GraphicsFormat.D24_UNorm_S8_UInt) { msaaSamples = _msaa });
            var desc = new RenderTextureDescriptor(w, h, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None);
            var ta = RenderTexture.GetTemporary(desc);
            var tb = RenderTexture.GetTemporary(desc);
            foreach (var t in new[] { target, ta, tb }) t.Create();
            var cmd = new CommandBuffer { name = "SolderNetwork " + glass.Id };
            try
            {
                // O brilho: o traço largo, cada pixel uma vez, e o desfoque gaussiano (fora do canvas é transparente).
                cmd.SetRenderTarget(target);
                cmd.ClearRenderTarget(true, true, Color.clear);
                SetCanvasMatrices(cmd, w, h);
                Solid(cmd, fills, quad, SilhouetteFill, Vector4.zero);
                if (!strokesB.IsEmpty(glowStroke))
                    Stroke(cmd, strokes, glowStroke, SilhouetteOnce, Rgba(SolderNetwork.GlowColor));
                Resolve(cmd, target, ta);
                var rect = new Vector4(0, 0, w, h);
                foreach (var (from, to, dir) in new[] { (ta, tb, Vector2.right), (tb, ta, Vector2.up) })
                {
                    cmd.SetRenderTarget(to);
                    SetEffectSource(cmd, from);
                    _props.Clear();
                    _props.SetVector(RectId, rect);
                    _props.SetFloat(SigmaId, (float)SolderNetwork.Blur);
                    _props.SetVector(DirectionId, dir);
                    cmd.DrawMesh(fills, Matrix4x4.identity, _effect, quad, EffectBlur, _props);
                }
                // A cópia pré-multiplica a fonte: tira antes a pré-multiplicação do desfoque.
                cmd.SetRenderTarget(tb);
                SetEffectSource(cmd, ta);
                cmd.DrawMesh(fills, Matrix4x4.identity, _effect, quad, EffectUnpremultiply, _props);

                // O brilho desfocado de volta e, por cima, o fio (source-over).
                cmd.SetRenderTarget(target);
                cmd.ClearRenderTarget(true, true, Color.clear);
                Solid(cmd, fills, quad, SilhouetteFill, Vector4.zero);
                SetEffectSource(cmd, tb);
                _props.Clear();
                _props.SetVector(MapId, new Vector4(1, 1, 0, 0));
                cmd.DrawMesh(fills, Matrix4x4.identity, _effect, quad, EffectCopy, _props);
                if (!strokesB.IsEmpty(lineStroke))
                    Stroke(cmd, strokes, lineStroke, SilhouetteOnce, Rgba(SolderNetwork.LineColor));
                Resolve(cmd, target, output);
                cmd.GenerateMips(output);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                cmd.Release();
                DestroyObject(fills);
                DestroyObject(strokes);
                RenderTexture.ReleaseTemporary(target);
                RenderTexture.ReleaseTemporary(ta);
                RenderTexture.ReleaseTemporary(tb);
            }
            return output;
        }
    }
}
