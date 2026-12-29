using Glasswright.UI.Paper;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Hud
{
    /// <summary>
    /// C18 · o desenho do cartão do dia: a parede de madeira iluminada atrás (HTML: #gwDay e #gwDay:before) e o papel com a
    /// sombra, em degradê, com a folha do calendário pousada nele (HTML: #gwDay > div, .gwCal div).
    /// </summary>
    internal static class DayCardArt
    {
        private const int GlowRings = 24, GlowSides = 64;

        // HTML: radial-gradient(1200px 700px at 40% 45%, #4a321f 0, #2b1c11 55%, #170f09 100%).
        private static readonly Vector2 GlowReach = new Vector2(1200, 700), GlowAt = new Vector2(.4f, .45f);
        private const float GlowMiddle = .55f;
        private static readonly Color GlowInner = new Color32(0x4A, 0x32, 0x1F, 255), GlowMid = new Color32(0x2B, 0x1C, 0x11, 255),
            GlowOuter = new Color32(0x17, 0x0F, 0x09, 255);

        // HTML: #gwDay:before, opacidade .18: riscos pretos de 2 px a cada 46 (92 graus) e claros de 1 px a cada 13.
        private const float PlankStep = 46, PlankWidth = 2, PlankTilt = 2 * Mathf.Deg2Rad, GrainStep = 13;
        private static readonly Color Plank = new Color(0, 0, 0, SoftShadow.DarkAlpha(.18f * .5f));

        // rgba(255, 220, 160, .12) a .18: a opacidade que dá a mesma cor misturando em luz linear sobre esta madeira.
        private static readonly Color Grain = new Color(1, 220 / 255f, 160 / 255f, .007f);

        // HTML: linear-gradient(#F6EFDC, #EDE0C2), borda #C9B386, raio 4, sombra 0 2px 0 #B9A274 e 0 10px 24px.
        private static readonly Color PaperTop = new Color32(0xF6, 0xEF, 0xDC, 255), PaperBottom = new Color32(0xED, 0xE0, 0xC2, 255),
            PaperEdge = new Color32(0xC9, 0xB3, 0x86, 255), PaperSide = new Color32(0xB9, 0xA2, 0x74, 255);

        internal static void DrawWall(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!(size.x > 0) || !(size.y > 0)) return;
            var at = Vector2.Scale(size, GlowAt);
            var mesh = ctx.Allocate((GlowRings + 1) * GlowSides, GlowRings * GlowSides * 6);
            for (var ring = 0; ring <= GlowRings; ring++)
            {
                var far = ring / (float)GlowRings;
                var tint = far < GlowMiddle ? Color.Lerp(GlowInner, GlowMid, far / GlowMiddle)
                    : Color.Lerp(GlowMid, GlowOuter, (far - GlowMiddle) / (1 - GlowMiddle));
                for (var i = 0; i < GlowSides; i++)
                {
                    var a = i * 2 * Mathf.PI / GlowSides;
                    var p = at + new Vector2(Mathf.Cos(a) * GlowReach.x, Mathf.Sin(a) * GlowReach.y) * far;
                    mesh.SetNextVertex(new Vertex { position = new Vector3(p.x, p.y, Vertex.nearZ), tint = tint });
                }
            }
            for (var ring = 0; ring < GlowRings; ring++)
            {
                for (var i = 0; i < GlowSides; i++)
                {
                    int a = ring * GlowSides + i, b = ring * GlowSides + (i + 1) % GlowSides;
                    mesh.SetNextIndex((ushort)a);
                    mesh.SetNextIndex((ushort)(a + GlowSides));
                    mesh.SetNextIndex((ushort)(b + GlowSides));
                    mesh.SetNextIndex((ushort)a);
                    mesh.SetNextIndex((ushort)(b + GlowSides));
                    mesh.SetNextIndex((ushort)b);
                }
            }
            Stripes(ctx, size, PlankStep, PlankWidth, PlankTilt, Plank);
            Stripes(ctx, size, GrainStep, 1, 0, Grain);
        }

        // HTML: repeating-linear-gradient; o degradê começa no canto e as listras ficam atravessadas nele.
        private static void Stripes(MeshGenerationContext ctx, Vector2 size, float step, float width, float tilt, Color color)
        {
            var along = new Vector2(Mathf.Cos(tilt), Mathf.Sin(tilt));
            var across = new Vector2(-along.y, along.x) * (size.x + size.y);
            var length = size.x * along.x + size.y * along.y;
            var start = size / 2 - along * length / 2;
            var count = Mathf.CeilToInt(length / step);
            var mesh = ctx.Allocate(count * 4, count * 6);
            for (var i = 0; i < count; i++)
            {
                Vector2 a = start + along * (i * step), b = a + along * width;
                foreach (var p in new[] { a - across, b - across, b + across, a + across })
                    mesh.SetNextVertex(new Vertex { position = new Vector3(p.x, p.y, Vertex.nearZ), tint = color });
            }
            for (var i = 0; i < count; i++)
                foreach (var k in new[] { 0, 1, 2, 0, 2, 3 }) mesh.SetNextIndex((ushort)(i * 4 + k));
        }

        /// <summary>O papel do elemento e, com a folha à vista, a sombra dela em <paramref name="leaf"/>.</summary>
        internal static void DrawPaper(MeshGenerationContext ctx, Rect? leaf)
        {
            var size = ctx.visualElement.layout.size;
            if (!(size.x > 0) || !(size.y > 0)) return;
            var brush = new CanvasBrush(ctx);
            SoftShadow.Draw(ctx, new Rect(0, 10, size.x, size.y), Shade(.45f), 24);
            brush.Rect(0, 2, size.x, size.y, 4);
            brush.Fill(PaperSide);
            brush.Rect(0, 0, size.x, size.y, 4);
            brush.Fill(PaperEdge);
            var mesh = ctx.Allocate(4, 6);
            foreach (var (x, y) in new[] { (1f, 1f), (size.x - 1, 1f), (size.x - 1, size.y - 1), (1f, size.y - 1) })
                mesh.SetNextVertex(new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = y < 2 ? PaperTop : PaperBottom });
            foreach (var k in new[] { 0, 1, 2, 0, 2, 3 }) mesh.SetNextIndex((ushort)k);
            if (leaf is not { } r) return;
            // HTML: 0 1px 0 #B9A274, 0 4px 10px rgba(20, 12, 6, .3).
            SoftShadow.Draw(ctx, new Rect(r.x, r.y + 4, r.width, r.height), Shade(.3f), 10);
            brush.Rect(r.x, r.y + 1, r.width, r.height, 3);
            brush.Fill(PaperSide);
        }

        private static Color Shade(float alpha) => new Color(20 / 255f, 12 / 255f, 6 / 255f, SoftShadow.DarkAlpha(alpha));
    }
}
