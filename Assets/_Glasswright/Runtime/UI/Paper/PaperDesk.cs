using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// A mesa escura atrás das telas de papel (HTML: #stage, radial-gradient(1200px 700px at 40% 45%, #4a321f, #2b1c11 55%,
    /// #170f09), e o veio do #stage:before, com opacidade .18).
    /// </summary>
    internal static class PaperDesk
    {
        private static readonly Color Light = new Color32(74, 50, 31, 255);
        private static readonly Color Middle = new Color32(43, 28, 17, 255);
        private static readonly Color Dark = new Color32(23, 15, 9, 255);

        private const float MiddleStop = 0.55f;
        private const int Columns = 48, Rows = 30;

        // HTML: repeating-linear-gradient(92deg, rgba(0,0,0,.5) 0 2px, transparent 2px 46px): o traço cai 2° para a esquerda.
        private const float VeinStep = 46f, VeinWidth = 2f, VeinSlope = 0.0349f, VeinAlpha = 0.09f;

        // HTML: repeating-linear-gradient(90deg, rgba(255,220,160,.12) 0 1px, transparent 1px 13px); .022 em luz linear é .005.
        private const float GrainStep = 13f;
        private static readonly Color Grain = new Color(1, 220 / 255f, 160 / 255f, 0.005f);

        /// <summary>A cor da mesa num ponto: a elipse tem 1200 × 700 num palco de 1600 × 900.</summary>
        internal static Color At(Vector2 point, Vector2 size)
        {
            var x = (point.x - size.x * 0.4f) / (size.x * 0.75f);
            var y = (point.y - size.y * 0.45f) / (size.y * 700f / 900f);
            var t = Mathf.Sqrt(x * x + y * y);
            return t < MiddleStop
                ? Color.Lerp(Light, Middle, t / MiddleStop)
                : Color.Lerp(Middle, Dark, (t - MiddleStop) / (1 - MiddleStop));
        }

        internal static void Draw(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!(size.x > 0) || !(size.y > 0)) return;
            PaperGrid.Fill(ctx, size, Columns, Rows, 0, p => At(p, size));

            var grains = Mathf.CeilToInt(size.x / GrainStep);
            var mesh = ctx.Allocate(grains * 4, grains * 6);
            for (var i = 0; i < grains; i++)
                PaperQuad.Add(mesh, i, new Vector2(i * GrainStep, 0), new Vector2(i * GrainStep + 1, 0), new Vector2(0, size.y), Grain);

            var lean = size.y * VeinSlope;
            var veins = Mathf.CeilToInt((size.x + lean) / VeinStep);
            var black = new Color(0, 0, 0, SoftShadow.DarkAlpha(VeinAlpha));
            mesh = ctx.Allocate(veins * 4, veins * 6);
            for (var i = 0; i < veins; i++)
                PaperQuad.Add(mesh, i, new Vector2(i * VeinStep, 0), new Vector2(i * VeinStep + VeinWidth, 0), new Vector2(-lean, size.y), black);
        }
    }
}
