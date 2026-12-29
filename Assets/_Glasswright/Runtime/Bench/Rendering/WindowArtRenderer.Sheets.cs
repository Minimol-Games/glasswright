using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Cutting;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Glasswright.Bench.Rendering
{
    public sealed partial class WindowArtRenderer
    {
        private const double SheetLead = .6; // HTML: largura_chumbo do vitral falso da folha
        private const int SheetSeed = 3; // HTML: Ei(…, oi + 3)

        /// <summary>
        /// D02 · uma folha de vidro da mesa de corte em <paramref name="width"/> × <paramref name="height"/> px: a cor da
        /// família (<paramref name="color"/>, HTML: rep[fm]) na folha <paramref name="option"/>, com o vidro dela, acesa
        /// (HTML: textura(fm, oi, w, h)). A textura é sRGB, com os bytes do canvas, para a UI ler como cor. Quem chama é
        /// dono da textura.
        /// </summary>
        public RenderTexture RenderCuttingSheet(ColorFamily family, string color, int option, int width, int height)
        {
            var rect = new[] { new double2(0, 0), new double2(width, 0), new double2(width, height), new double2(0, height) };
            var region = new StainedGlassRegion(rect, SheetOptions.Color(color, option, family),
                SheetOptions.All[option].Glass ?? "catedral", "folha");
            var glass = new StainedGlass("FOLHA-" + family.HtmlId(), "retangular", width, height, rect, new[] { region },
                leadWidth: SheetLead);

            var output = new RenderTexture(width, height, GraphicsFormat.R8G8B8A8_SRGB, GraphicsFormat.None)
            {
                name = $"CuttingSheet_{family}_{option}_{width}x{height}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            output.Create();
            var plain = RenderTexture.GetTemporary(new RenderTextureDescriptor(width, height, GraphicsFormat.R8G8B8A8_UNorm,
                GraphicsFormat.None));
            var target = RenderTexture.GetTemporary(new RenderTextureDescriptor(width, height, GraphicsFormat.R8G8B8A8_UNorm,
                GraphicsFormat.D24_UNorm_S8_UInt) { msaaSamples = _msaa });
            foreach (var t in new[] { plain, target }) t.Create();
            var plan = new Plan(glass, 1, true, width, height, _maxChordError, false, option + SheetSeed);
            var cmd = new CommandBuffer { name = output.name };
            try
            {
                cmd.SetRenderTarget(target);
                cmd.ClearRenderTarget(true, true, Color.clear);
                SetCanvasMatrices(cmd, width, height);
                plan.DrawSheet(cmd, this, target, plain);
                Resolve(cmd, target, plain);
                // Os bytes sRGB do canvas passam como estão; a textura sRGB os devolve como cor linear.
                cmd.CopyTexture(plain, 0, 0, output, 0, 0);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                cmd.Release();
                plan.Dispose();
                RenderTexture.ReleaseTemporary(target);
                RenderTexture.ReleaseTemporary(plain);
            }
            return output;
        }
    }
}
