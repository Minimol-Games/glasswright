using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// O botão de voltar das telas da bancada, na pasta da galeria e nas Opções (HTML: #palco .btn.icone.canto-voltar): o
    /// degradê #F9F1DD → #EADCB8, a lateral rgba(110,80,40,.25) de 2px e a seta. A cor de cima e o fio vêm do USS, que o
    /// alto contraste troca.
    /// </summary>
    internal static class BackButtonArt
    {
        private static readonly Color Side = new Color(110 / 255f, 80 / 255f, 40 / 255f, 0.25f);

        // HTML: a seta de 24 unidades num ícone de 22 px, no botão de 53.
        private const float ArrowReach = 0.121f;
        private const float ArrowStroke = 0.035f;

        /// <summary>A cor do pé do degradê: a de cima escurecida como no HTML.</summary>
        internal static Color Foot(Color top) => new Color(top.r * 234f / 249f, top.g * 220f / 241f, top.b * 184f / 221f, top.a);

        internal static void Draw(MeshGenerationContext ctx)
        {
            var e = ctx.visualElement;
            var size = e.layout.size;
            if (!(size.x > 0) || !(size.y > 0)) return;
            var style = e.resolvedStyle;
            var radius = style.borderTopLeftRadius;
            var brush = new CanvasBrush(ctx);
            brush.Polygon(RoundedGradient.Outline(new Rect(0, 2, size.x, size.y), radius, radius));
            brush.Fill(Side);
            brush.Polygon(RoundedGradient.Outline(new Rect(0, 0, size.x, size.y), radius, radius));
            brush.Fill(style.borderTopColor);
            var edge = style.borderTopWidth;
            RoundedGradient.Fill(ctx, RoundedGradient.Outline(new Rect(edge, edge, size.x - edge * 2, size.y - edge * 2),
                radius - edge, radius - edge), edge, size.y - edge, style.backgroundColor, Foot(style.backgroundColor));
            Arrow(ctx.painter2D, size, style.color);
        }

        private static void Arrow(Painter2D p, Vector2 size, Color ink)
        {
            var c = size / 2;
            var r = size.x * ArrowReach;
            p.strokeColor = ink;
            p.lineWidth = size.x * ArrowStroke;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(new Vector2(c.x + r, c.y));
            p.LineTo(new Vector2(c.x - r, c.y));
            p.MoveTo(new Vector2(c.x, c.y - r));
            p.LineTo(new Vector2(c.x - r, c.y));
            p.LineTo(new Vector2(c.x, c.y + r));
            p.Stroke();
        }
    }
}
