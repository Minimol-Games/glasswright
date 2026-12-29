using Glasswright.UI.Paper;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Hud
{
    /// <summary>
    /// C11 · o desenho do banner da casa: a faixa que some nas pontas, o cartão ao lado, o papel do bilhete e a moeda.
    /// </summary>
    internal static class BannerArt
    {
        // HTML: #banner, o papel #F1E6CC e o fio #B88A3A, sumindo nas pontas (0 → 14% → 86% → 100%).
        private static readonly Color Paper = new Color32(0xF1, 0xE6, 0xCC, 255), Rule = new Color32(0xB8, 0x8A, 0x3A, 255);

        // HTML: .coin, aro #8A6420, anel de papel e miolo #B88A3A.
        private static readonly Color CoinRim = new Color32(0x8A, 0x64, 0x20, 255);

        // HTML: #banner.side, borda #C9B386, raio .6em, sombra 0 2px 0 #B9A274 e 0 10px 24px rgba(20, 12, 6, .45).
        private const float CardRadius = 11.5f;
        private static readonly Color CardEdge = new Color32(0xC9, 0xB3, 0x86, 255), CardSide = new Color32(0xB9, 0xA2, 0x74, 255);

        // HTML: .gw10recibo, linear-gradient(#FBF4E2, #EEDFBE), sombra 0 2px 7px rgba(0, 0, 0, .45).
        private static readonly Color NoteTop = new Color32(0xFB, 0xF4, 0xE2, 255), NoteBottom = new Color32(0xEE, 0xDF, 0xBE, 255);

        // HTML: linear-gradient(90deg, transparent, #F1E6CC 14%, #F1E6CC 86%, transparent) e os fios de 1px.
        internal static void DrawStrip(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!(size.x > 0) || !(size.y > 0)) return;
            Fade(ctx, new Rect(0, 0, size.x, size.y), Paper);
            Fade(ctx, new Rect(0, 0, size.x, 1), Rule);
            Fade(ctx, new Rect(0, size.y - 1, size.x, 1), Rule);
        }

        internal static void DrawCard(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!(size.x > 0) || !(size.y > 0)) return;
            var brush = new CanvasBrush(ctx);
            SoftShadow.Draw(ctx, new Rect(0, 10, size.x, size.y),
                new Color(20 / 255f, 12 / 255f, 6 / 255f, SoftShadow.DarkAlpha(.45f)), 24);
            brush.Rect(0, 2, size.x, size.y, CardRadius);
            brush.Fill(CardSide);
            brush.Rect(0, 0, size.x, size.y, CardRadius);
            brush.Fill(CardEdge);
            brush.Rect(1, 1, size.x - 2, size.y - 2, CardRadius - 1);
            brush.Fill(Paper);
        }

        internal static void DrawNote(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!(size.x > 0) || !(size.y > 0)) return;
            SoftShadow.Draw(ctx, new Rect(0, 2, size.x, size.y), new Color(0, 0, 0, SoftShadow.DarkAlpha(.45f)), 7);
            var mesh = ctx.Allocate(4, 6);
            foreach (var (x, y) in new[] { (0f, 0f), (size.x, 0f), (size.x, size.y), (0f, size.y) })
                mesh.SetNextVertex(new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = y > 0 ? NoteBottom : NoteTop });
            foreach (var k in new[] { 0, 1, 2, 0, 2, 3 }) mesh.SetNextIndex((ushort)k);
        }

        // HTML: .coin, aro de .14em, anel de papel de .14em e miolo #B88A3A.
        internal static void DrawCoin(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.width;
            if (!(size > 0)) return;
            var p = ctx.painter2D;
            var centre = new Vector2(size / 2, size / 2);
            Disc(p, centre, size / 2, CoinRim);
            Disc(p, centre, size / 2 - size * 0.14f, Paper);
            Disc(p, centre, size / 2 - size * 0.28f, Rule);
        }

        // Uma faixa que vai do transparente à cor em 14% e volta em 86%, com a cor por vértice.
        private static void Fade(MeshGenerationContext ctx, Rect r, Color c)
        {
            var clear = new Color(c.r, c.g, c.b, 0);
            var xs = new[] { r.xMin, r.xMin + r.width * 0.14f, r.xMin + r.width * 0.86f, r.xMax };
            var colors = new[] { clear, c, c, clear };
            var mesh = ctx.Allocate(8, 18);
            for (var k = 0; k < 4; k++)
            {
                mesh.SetNextVertex(new Vertex { position = new Vector3(xs[k], r.yMin, Vertex.nearZ), tint = colors[k] });
                mesh.SetNextVertex(new Vertex { position = new Vector3(xs[k], r.yMax, Vertex.nearZ), tint = colors[k] });
            }
            for (var k = 0; k < 3; k++)
                foreach (var i in new[] { 0, 2, 1, 1, 2, 3 }) mesh.SetNextIndex((ushort)(k * 2 + i));
        }

        private static void Disc(Painter2D p, Vector2 centre, float radius, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            p.Arc(centre, radius, Angle.Degrees(0), Angle.Degrees(360));
            p.Fill();
        }
    }
}
