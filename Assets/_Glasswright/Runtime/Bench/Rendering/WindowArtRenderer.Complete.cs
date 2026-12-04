using System;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Glasswright.Bench.Rendering
{
    public sealed partial class WindowArtRenderer
    {
        private static readonly int SaturationId = Shader.PropertyToID("_Saturation");

        /// <summary>
        /// D13 · o florescer da mesa completa (HTML: _florescer): o vitral em min(1, s)·,5 px por px do desenho (s, a escala
        /// da mesa), desenhado a <see cref="TableCompletion.BloomScale"/> num canvas com <see cref="TableCompletion.BloomPad"/>
        /// px da mesa de margem, desfocado <see cref="TableCompletion.BloomBlur"/> px e saturado
        /// <see cref="TableCompletion.BloomSaturation"/>. Alfa reto; quem desenha soma em screen sobre o retângulo do vitral
        /// com a margem. Quem chama é dono da textura.
        /// </summary>
        public RenderTexture RenderCompletionBloom(StainedGlass glass, bool lit)
        {
            if (_effect == null) throw new InvalidOperationException("WindowArtStyle sem o shader dos efeitos.");
            var fit = TableBoardFit.For(glass);
            double s = fit.Scale, a = TableCompletion.BloomScale, pad = TableCompletion.BloomPad;
            var art = Render(glass, math.min(1, s) * .5, lit);
            // HTML: z2((W·s + 2o)·a, (H·s + 2o)·a); a arte em (o·a, o·a) com W·s·a × H·s·a.
            int w = math.max(1, (int)((glass.Width * s + pad * 2) * a));
            int h = math.max(1, (int)((glass.Height * s + pad * 2) * a));
            double artW = glass.Width * s * a, artH = glass.Height * s * a, off = pad * a;

            var meshB = new ArtMeshBuilder();
            var quad = meshB.Add(Rect(0, 0, w, h));
            var artQuad = meshB.Add(Rect(off, off, artW, artH));
            var meshes = meshB.Build("CompletionBloom");
            var output = NewOutput(w, h, $"CompletionBloom_{glass.Id}");
            var desc = new RenderTextureDescriptor(w, h, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None);
            var ta = RenderTexture.GetTemporary(desc);
            var tb = RenderTexture.GetTemporary(desc);
            foreach (var t in new[] { ta, tb }) t.Create();
            var cmd = new CommandBuffer { name = "CompletionBloom " + glass.Id };
            try
            {
                // A arte reduzida no lugar dela (fonte = (canvas − margem) / escala), pré-multiplicada.
                cmd.SetRenderTarget(ta);
                cmd.ClearRenderTarget(false, true, Color.clear);
                SetCanvasMatrices(cmd, w, h);
                SetEffectSource(cmd, art);
                _props.Clear();
                _props.SetVector(MapId, new Vector4((float)(artW / art.width), (float)(artH / art.height), (float)off,
                    (float)off));
                cmd.DrawMesh(meshes, Matrix4x4.identity, _effect, artQuad, EffectCopy, _props);

                // blur(7px): fora do canvas é transparente.
                var rect = new Vector4(0, 0, w, h);
                foreach (var (from, to, dir) in new[] { (ta, tb, Vector2.right), (tb, ta, Vector2.up) })
                {
                    cmd.SetRenderTarget(to);
                    SetEffectSource(cmd, from);
                    _props.Clear();
                    _props.SetVector(RectId, rect);
                    _props.SetFloat(SigmaId, (float)TableCompletion.BloomBlur);
                    _props.SetVector(DirectionId, dir);
                    cmd.DrawMesh(meshes, Matrix4x4.identity, _effect, quad, EffectBlur, _props);
                }

                // saturate(1,4) na cor sem pré-multiplicar.
                cmd.SetRenderTarget(output);
                SetEffectSource(cmd, ta);
                _props.Clear();
                _props.SetFloat(SaturationId, (float)TableCompletion.BloomSaturation);
                cmd.DrawMesh(meshes, Matrix4x4.identity, _effect, quad, EffectSaturate, _props);
                cmd.GenerateMips(output);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                cmd.Release();
                DestroyObject(meshes);
                RenderTexture.ReleaseTemporary(ta);
                RenderTexture.ReleaseTemporary(tb);
                art.Release();
                DestroyObject(art);
            }
            return output;
        }
    }
}
