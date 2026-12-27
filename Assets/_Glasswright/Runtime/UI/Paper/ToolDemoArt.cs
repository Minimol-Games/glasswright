using System.Collections.Generic;
using Glasswright.Core.Bench.Tools;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// E05, E08 · o desenho de cada demonstração num instante do laço, em px do canvas de 510 × 300 (HTML: DEMOS, piece, table,
    /// scat). As legendas são texto por cima (<see cref="ToolDemoFrame"/>) e a lente da lupa é um elemento à parte.
    /// </summary>
    internal static class ToolDemoArt
    {
        public const float Width = 510, Height = 300;

        /// <summary>A lupa: o raio da lente e o aumento (HTML: R, scale(2.5, 2.5)).</summary>
        public const float LensRadius = 56, LensZoom = 2.5f;

        private static readonly Color Lead = Hex(0x2B241C), Paper = Hex(0xF1E6CC), Brown = Hex(0x8C7350), Brass = Hex(0xB88A3A), Wood = Hex(0x6B4A2E);
        private static readonly Color Cloth = Hex(0xE8DDC8), Dust = Hex(0xE2D6BC), DropShadow = new Color(0, 0, 0, .45f);

        // HTML: PAL.
        private static readonly Color[] Glass = { Hex(0xB3261E), Hex(0xE79A1C), Hex(0x2F8A4F), Hex(0x2A55C9), Hex(0xECE6D6) };

        private static readonly Vector2[][] Outlines = MakeOutlines();
        private static readonly List<Vector4> Specks = new List<Vector4>();

        /// <summary>O centro da lente no instante (HTML: lx, ly).</summary>
        public static Vector2 Lens(double t)
        {
            var a = (float)t * Mathf.PI * 2;
            return new Vector2(Width / 2 + Mathf.Cos(a) * 90, Height / 2 + Mathf.Sin(a * 2) * 40);
        }

        public static void Draw(ToolDemoBrush b, string demo, double t)
        {
            switch (demo)
            {
                case "lupa": Magnifier(b); break;
                case "pano": SoftCloth(b, t); break;
                case "cor": Sort(b, demo, t, 5); break;
                case "forma": Sort(b, demo, t, 3); break;
                case "local": Locator(b, t); break;
                case "luz": LightTable(b, t); break;
                case "chumbo": LeadFilter(b, t); break;
                case "contra": AgainstTheLight(b, t); break;
                case "borda": Border(b, t); break;
                case "ref": Reference(b, t); break;
                case "panoc": Cleaning(b, t); break;
                case "espalhar": Spread(b, t); break;
                case "montes": Piles(b, t); break;
                case "ferro": Iron(b, t); break;
            }
        }

        /// <summary>O aro e o cabo da lupa, com o centro da lente em <paramref name="at"/>.</summary>
        public static void DrawLensRim(ToolDemoBrush b, Vector2 at)
        {
            b.Circle(at.x, at.y, LensRadius);
            b.Stroke(Brass, 7);
            b.Circle(at.x, at.y, LensRadius + 4);
            b.Stroke(Hex(0x6D4D17), 2);
            b.Begin();
            b.Move(at.x + LensRadius * .72f, at.y + LensRadius * .72f);
            b.Line(at.x + LensRadius * 1.5f, at.y + LensRadius * 1.5f);
            b.Stroke(Hex(0x3A2416), 11, true);
        }

        private static void Magnifier(ToolDemoBrush b)
        {
            Table(b);
            const float ox = Width / 2 - 100, oy = Height / 2 - 60;
            Mounted(b, ox, oy);
            b.Circle(ox + 102, oy + 52, 3);
            b.Fill(Lead);
            b.Begin();
            b.Move(ox + 92, oy + 60);
            b.Curve(ox + 102, oy + 44, ox + 112, oy + 60);
            b.Stroke(Lead, 1);
            b.Arc(ox + 102, oy + 52, 7, 3.4f, 6);
            b.Stroke(Lead, 1);
        }

        private static void SoftCloth(ToolDemoBrush b, double t)
        {
            Table(b);
            const float ox = Width / 2 - 100, oy = Height / 2 - 60, reach = 46;
            Mounted(b, ox, oy);
            Vector2 Path(float v) => new Vector2(ox - 20 + v * 240, oy + 60 + Mathf.Sin(v * Mathf.PI * 3) * 38);
            var u = Part(t, .12, .8);
            var r = new ToolDemoRandom(3);
            Specks.Clear();
            for (var i = 0; i < 520; i++)
            {
                float x = ox + Next(ref r) * 200, y = oy + Next(ref r) * 120;
                var dense = .25f + .75f * Mathf.Pow(Mathf.Sin(x * .045f) * Mathf.Cos(y * .06f) * .5f + .5f, 1.5f);
                var a = Next(ref r);
                if (a > dense) continue;
                var v = (x - ox + 20) / 240;
                if (v < u && Mathf.Abs(y - Path(v).y) < reach) continue;
                Specks.Add(new Vector4(x, y, 1 + Next(ref r) * 2.2f, .35f + a * .5f));
            }
            b.Dots(Specks, Dust);
            // O tracejado do pano comum fica todo debaixo deste pano, como no HTML: não é desenhado.
            var at = Path(u);
            var saved = b.Push(at.x, at.y, Mathf.Sin((float)t * 40) * .08f);
            Rag(b, 30, 46, 52, 36);
            b.Begin();
            b.Move(-12, -40);
            b.Curve(-4, 0, -14, 40);
            b.Move(10, -42);
            b.Curve(18, 0, 8, 42);
            b.Stroke(new Color(Brown.r, Brown.g, Brown.b, .5f), 2);
            b.Pop(saved);
        }

        private static void Sort(ToolDemoBrush b, string demo, double t, int groups)
        {
            Table(b);
            var k = Effect(demo, t);
            var cell = Width / groups;
            for (var g = 0; g < groups; g++)
                Tray(b, (g + .5f) * cell - cell / 2 + 8, Height - 118, cell - 16, 84, k);
            var count = new int[groups];
            for (var i = 0; i < ToolDemo.Pieces.Count; i++)
            {
                var p = ToolDemo.Pieces[i];
                var g = demo == "cor" ? p.Color : p.Kind;
                var j = count[g]++;
                var from = Loose(p, Width, Height - 60);
                var to = new Vector2((g + .5f) * cell + (j % 3 - 1) * 20, Height - 92 + j / 3 * 17);
                Piece(b, i, Vector2.LerpUnclamped(from, to, k), Turn(p) * (1 - k), 1 - .45f * k, shadow: 4);
            }
        }

        private static void Locator(ToolDemoBrush b, double t)
        {
            Table(b);
            const float w = 260, h = 156, ox = Width / 2 - w / 2 + 30, oy = Height / 2 - h / 2 - 6;
            b.Rect(ox, oy, w, h);
            b.Fill(Paper);
            b.Stroke(Brown, 2);
            b.Begin();
            for (var i = 1; i < 6; i++)
            {
                b.Move(ox + i * w / 6, oy);
                b.Line(ox + i * w / 6, oy + h);
                b.Move(ox, oy + i * h / 6);
                b.Line(ox + w, oy + i * h / 6);
            }
            b.Stroke(new Color(Brown.r, Brown.g, Brown.b, .35f), 1);
            const float tx = ox + w * .72f, ty = oy + h * .3f;
            var step = ToolDemo.LocatorStep(t);
            var pulse = .5f + .5f * Mathf.Sin((float)t * 50);
            var light = Hex(0xE2B866);
            light.a = .3f + .15f * pulse;
            if (step == 0 && t > .08 || step == 1)
            {
                if (step == 0) b.Rect(ox + w / 2, oy, w / 2, h / 2);
                else b.Rect(ox + w * 4 / 6, oy + h / 6, w / 6, h / 6 * 1.5f);
                b.Fill(light);
                b.Stroke(Brass, 3);
            }
            if (step >= 2)
            {
                b.Circle(tx, ty, 10 + (step == 2 ? 8 * pulse : 0));
                b.Stroke(Brass, 3);
                b.Begin();
                b.Move(tx - 22, ty);
                b.Line(tx + 22, ty);
                b.Move(tx, ty - 22);
                b.Line(tx, ty + 22);
                b.Stroke(Brass, 3);
            }
            var k = Part(t, .8, .92);
            Piece(b, 7, Vector2.Lerp(new Vector2(34, Height - 44), new Vector2(tx, ty), k), .4f * (1 - k), shadow: 8 * (1 - k) + 1);
        }

        private static void LightTable(ToolDemoBrush b, double t)
        {
            var k = Effect("luz", t);
            Table(b);
            if (k > 0)
            {
                b.Alpha = k;
                Table(b, true);
                b.Glow(Width / 2, Height / 2, Width * .6f, new Color(1, 250 / 255f, 225 / 255f, .9f));
                b.Alpha = 1;
            }
            for (var i = 0; i < ToolDemo.Pieces.Count; i++)
                Piece(b, i, Scattered(i), Turn(ToolDemo.Pieces[i]), glow: 14 * k, dark: .62f * (1 - k));
        }

        private static void LeadFilter(ToolDemoBrush b, double t)
        {
            var k = Effect("chumbo", t);
            Table(b);
            for (var i = 0; i < ToolDemo.Pieces.Count; i++)
            {
                var p = ToolDemo.Pieces[i];
                if (p.Lead)
                    Piece(b, i, Scattered(i), Turn(p), shadow: 6 * k, width: 2.5f + 3.5f * k, stroke: k > .5f ? Hex(0x111111) : Lead);
                else Piece(b, i, Scattered(i), Turn(p), alpha: 1 - .75f * k);
            }
        }

        private static void AgainstTheLight(ToolDemoBrush b, double t)
        {
            const int held = 6;
            var k = Effect("contra", t);
            Table(b);
            for (var i = 0; i < ToolDemo.Pieces.Count; i++)
                if (i != held) Piece(b, i, Scattered(i), Turn(ToolDemo.Pieces[i]));
            var middle = new Vector2(Width / 2, Height / 2 - 10);
            if (k > 0) b.Glow(middle.x, middle.y, 120, new Color(1, 244 / 255f, 200 / 255f, .75f * k));
            Piece(b, held, Vector2.Lerp(Scattered(held), middle, k), Turn(ToolDemo.Pieces[held]) * (1 - k), 1 + 1.6f * k,
                shadow: 18 * k, glow: 20 * k);
        }

        private static void Border(ToolDemoBrush b, double t)
        {
            var k = Effect("borda", t);
            Table(b);
            for (var i = 0; i < ToolDemo.Pieces.Count; i++)
            {
                var p = ToolDemo.Pieces[i];
                if (p.Kind < 2) Piece(b, i, Scattered(i), Turn(p), shadow: 7 * k, glow: 6 * k);
                else Piece(b, i, Scattered(i), Turn(p), alpha: 1 - .75f * k);
            }
        }

        private static void Reference(ToolDemoBrush b, double t)
        {
            Table(b);
            const float ox = Width / 2 - 150, oy = Height / 2 - 70;
            var k = Effect("ref", t);
            b.Rect(ox - 8, oy - 8, 216, 136);
            b.Fill(Paper);
            b.Stroke(Brown, 2);
            for (var i = 0; i < 6; i++) Piece(b, i, Home(i, ox, oy));
            // O cartão do desenho, no canto: entra e sai.
            if (k > 0)
            {
                b.Alpha = k;
                var saved = b.Push(Width - 150, Height - 128 + 30 * (1 - k), .04f);
                var card = new[] { new Vector2(-8, -8), new Vector2(128, -8), new Vector2(128, 84), new Vector2(-8, 84) };
                b.Shadow(card, DropShadow, 10, 0);
                b.Polygon(card);
                b.Fill(Hex(0xF6EFDC));
                var small = b.Push(0, 0, 0, .6f);
                for (var i = 0; i < ToolDemo.Pieces.Count; i++) Piece(b, i, Home(i, 0, 0), width: 2);
                b.Pop(small);
                b.Pop(saved);
                b.Alpha = 1;
            }
            const int placed = 9;
            var kk = Part(t, .5, .72) * (1 - Part(t, .9, .97));
            Piece(b, placed, Vector2.Lerp(new Vector2(40, Height - 56), Home(placed, ox, oy), kk), .5f * (1 - kk),
                shadow: 8 * (1 - kk) + 1);
        }

        private static void Cleaning(ToolDemoBrush b, double t)
        {
            const int cleaned = 6;
            const float cx = Width / 2, cy = Height / 2 - 12, zoom = 3.1f;
            Table(b);
            var u = (float)ToolDemo.Rubbed(t);
            Piece(b, cleaned, new Vector2(cx, cy), 0, zoom, shadow: 8, glow: 18 * Part(t, .8, .88) * (1 - Part(t, .93, 1)));
            // Três passadas, a do meio na volta (HTML: path).
            var row = Mathf.FloorToInt(u * 3);
            var back = row % 2 == 1;
            var at = new Vector2(cx - 80 + u * 3 % 1 * 160 * (back ? -1 : 1) + (back ? 160 : 0), cy - 44 + Mathf.Min(2.999f, u * 3) * 30);
            var r = new ToolDemoRandom(11);
            Specks.Clear();
            for (var i = 0; i < 420; i++)
            {
                float x = cx - 90 + Next(ref r) * 180, y = cy - 70 + Next(ref r) * 140, a = Next(ref r), line = (y - (cy - 44)) / 30 + .5f;
                if (line < u * 3 - .5f || Mathf.Abs(line - u * 3) < .8f && Vector2.Distance(new Vector2(x, y), at) < 40) continue;
                var radius = 1.2f + Next(ref r) * 2.4f;
                if (Inside(Outlines[cleaned], new Vector2(x - cx, y - cy) / zoom)) Specks.Add(new Vector4(x, y, radius, .4f + a * .5f));
            }
            b.Dots(Specks, Dust);
            var saved = b.Push(at.x, at.y, Mathf.Sin((float)t * 60) * .1f);
            Rag(b, 24, 20, 26, 30);
            b.Pop(saved);
        }

        private static void Spread(ToolDemoBrush b, double t)
        {
            const int columns = 5;
            Table(b);
            var k = Effect("espalhar", t);
            for (var i = 0; i < ToolDemo.Pieces.Count; i++)
            {
                var p = ToolDemo.Pieces[i];
                var heap = new Vector2(Width / 2 + ((float)p.Scatter.x - .5f) * 70, Height / 2 - 16 + ((float)p.Scatter.y - .5f) * 50);
                var spot = new Vector2(56 + i % columns * ((Width - 112) / (columns - 1)), 44 + i / columns * ((Height - 110) / 2));
                Piece(b, i, Vector2.Lerp(heap, spot, k), Turn(p) * (1 - k), shadow: 4);
            }
        }

        private static void Piles(ToolDemoBrush b, double t)
        {
            const int piles = 3;
            const float wide = 96, tall = (Height - 60) / piles;
            Table(b);
            for (var g = 0; g < piles; g++) Tray(b, Width - wide - 10, 16 + g * tall, wide, tall - 8, 1);
            var count = new int[piles];
            Vector2? hand = null;
            for (var i = 0; i < ToolDemo.Pieces.Count; i++)
            {
                var p = ToolDemo.Pieces[i];
                var g = p.Color % piles;
                var j = count[g]++;
                var starts = .08 + (double)i / ToolDemo.Pieces.Count * .7;
                var k = Part(t, starts, starts + .12) * (1 - Part(t, .93, .99));
                var pile = new Vector2(Width - wide + 14 + j % 3 * 26, 36 + g * tall + j / 3 * 22);
                var at = Vector2.Lerp(Loose(p, Width - wide - 30, Height - 30), pile, k);
                var moving = k > 0 && k < 1;
                Piece(b, i, at, Turn(p) * (1 - k), 1 - .4f * k, shadow: moving ? 10 : 3);
                if (moving) hand = at;
            }
            if (!(hand is Vector2 h)) return;
            b.Polygon(h + new Vector2(4, 4), h + new Vector2(4, 24), h + new Vector2(10, 18), h + new Vector2(19, 18));
            b.Fill(Hex(0xF6EFDC));
            b.Stroke(Hex(0x2B1C11), 1.5f);
        }

        private static void Iron(ToolDemoBrush b, double t)
        {
            Table(b);
            const float cx = Width / 2 - 50, cy = Height / 2 - 6, start = -Mathf.PI / 2, turn = Mathf.PI * 2;
            var phase = ToolDemo.SolderPhase(t);
            var hold = Part(phase, .12, .2);
            var released = phase > .7;
            var flash = Part(phase, .7, .76) * (1 - Part(phase, .86, 1));
            // Quatro vidros e a cruz de chumbo.
            Pane(b, Glass[3], cx - 92, cy - 62);
            Pane(b, Glass[1], cx + 4, cy - 62);
            Pane(b, Glass[2], cx - 92, cy + 4);
            Pane(b, Glass[0], cx + 4, cy + 4);
            b.Begin();
            b.Move(cx - 92, cy);
            b.Line(cx + 92, cy);
            b.Move(cx, cy - 62);
            b.Line(cx, cy + 62);
            b.Stroke(Lead, 8);
            // A junção: cinza antes, prata depois de soldar.
            var joint = 9 + 3 * flash;
            if (flash > 0) b.Glow(cx, cy, joint + 26 * flash, new Color(1, 243 / 255f, 196 / 255f, .5f));
            b.Circle(cx, cy, joint);
            b.Fill(released ? Hex(0xDFE3E6) : Hex(0x8A8F94));
            // O medidor em volta da junção: a faixa dourada e o ponteiro.
            if (hold > 0 && phase < .86)
            {
                b.Alpha = hold * (1 - Part(phase, .78, .86));
                b.Circle(cx, cy, 30);
                b.Stroke(new Color(20 / 255f, 12 / 255f, 7 / 255f, .7f), 7);
                b.Arc(cx, cy, 30, start + turn * .72f, start + turn * .88f);
                b.Stroke(Hex(0xE7C477), 7);
                var angle = start + turn * .8f * Part(phase, .2, .68);
                b.Begin();
                b.Move(cx + Mathf.Cos(angle) * 22, cy + Mathf.Sin(angle) * 22);
                b.Line(cx + Mathf.Cos(angle) * 38, cy + Mathf.Sin(angle) * 38);
                b.Stroke(Color.white, 3);
                b.Alpha = 1;
            }
            // O ferro: encosta enquanto segura, levanta ao soltar.
            var up = released ? Part(phase, .7, .8) : 1 - hold;
            var saved = b.Push(cx + 10 + up * 26, cy - 10 - up * 30, -.75f);
            b.Polygon(new Vector2(-14, 0), new Vector2(4, -7), new Vector2(60, -7), new Vector2(60, 7), new Vector2(4, 7));
            b.Fill(Hex(0xB9BDC1));
            b.Stroke(Lead, 1.5f);
            b.Rect(60, -11, 74, 22, 8);
            b.Fill(Hex(0x6B4526));
            b.Stroke(Lead, 1.5f);
            b.Pop(saved);
        }

        private static void Pane(ToolDemoBrush b, Color color, float x, float y)
        {
            b.Rect(x, y, 88, 58);
            b.Fill(color);
        }

        // HTML: table, a madeira ou, com a mesa de luz acesa, o tampo claro.
        private static void Table(ToolDemoBrush b, bool lit = false)
        {
            var top = lit ? Hex(0xE9DCB4) : Wood;
            b.Rect(0, 0, Width, Height);
            b.Fill(top);
            b.Begin();
            for (var x = 0; x < Width; x += 22)
            {
                b.Move(x, 0);
                b.Line(x + 6, Height);
            }
            b.Stroke(lit ? Over(top, Color.white, .5f) : Over(top, Color.black, .14f), 1);
        }

        private static void Tray(ToolDemoBrush b, float x, float y, float w, float h, float shown)
        {
            if (shown <= 0) return;
            b.Rect(x, y, w, h, 6);
            b.Fill(Over(Wood, Paper, .16f * shown));
            b.Stroke(Over(Wood, Paper, .6f * shown), 1.5f);
        }

        // O pano: quatro curvas em volta do centro.
        private static void Rag(ToolDemoBrush b, float x, float y, float topY, float sideX)
        {
            b.Begin();
            b.Move(-x, -y);
            b.Curve(0, -topY, x, -y);
            b.Curve(sideX, 0, x, y);
            b.Curve(0, topY, -x, y);
            // Sem Close: com a última curva já no começo, ele risca uma linha até o canto do desenho.
            b.Curve(-sideX, 0, -x, -y);
            b.Fill(Cloth);
            b.Stroke(Brown, 2, true);
        }

        private static void Mounted(ToolDemoBrush b, float ox, float oy)
        {
            for (var i = 0; i < ToolDemo.Pieces.Count; i++) Piece(b, i, Home(i, ox, oy));
        }

        // HTML: piece. O brilho da cor, quando há, toma o lugar da sombra e fica com o deslocamento dela.
        private static void Piece(ToolDemoBrush b, int index, Vector2 at, float rotation = 0, float scale = 1, float alpha = 1,
            float shadow = 0, float glow = 0, float dark = 0, float width = 2.5f, Color? stroke = null)
        {
            var outline = Outlines[index];
            var color = Glass[ToolDemo.Pieces[index].Color];
            var faded = b.Alpha;
            b.Alpha = faded * alpha;
            var saved = b.Push(at.x, at.y, rotation, scale);
            if (glow > 0) b.Shadow(outline, color, glow, shadow / 2);
            else if (shadow > 0) b.Shadow(outline, DropShadow, shadow, shadow / 2);
            b.Polygon(outline);
            var body = Over(color, Hex(0x28190C), dark);
            b.Fill(body);
            b.Polygon(outline[0], outline[1], outline[1] * .3f);
            b.Fill(Over(body, Color.white, .22f));
            b.Polygon(outline);
            b.Stroke(stroke ?? Lead, width);
            b.Pop(saved);
            b.Alpha = faded;
        }

        private static Vector2 Home(int index, float ox, float oy)
        {
            var home = ToolDemo.Pieces[index].Home;
            return new Vector2(ox + (float)home.x, oy + (float)home.y);
        }

        // HTML: scat(p, W, H - 24).
        private static Vector2 Scattered(int index) => Loose(ToolDemo.Pieces[index], Width, Height - 24);

        private static Vector2 Loose(ToolDemoPiece p, float w, float h) =>
            new Vector2(30 + (float)p.Scatter.x * (w - 60), 30 + (float)p.Scatter.y * (h - 60));

        private static float Turn(ToolDemoPiece p) => (float)p.Rotation;

        private static float Part(double t, double a, double b) => (float)ToolDemo.Part(t, a, b);

        private static float Effect(string demo, double t) => (float)ToolDemo.Effect(demo, t);

        private static float Next(ref ToolDemoRandom r) => (float)r.Next();

        private static bool Inside(Vector2[] polygon, Vector2 at)
        {
            for (var i = 0; i < polygon.Length; i++)
            {
                Vector2 a = polygon[i], b = polygon[(i + 1) % polygon.Length];
                if ((b.x - a.x) * (at.y - a.y) - (b.y - a.y) * (at.x - a.x) < 0) return false;
            }
            return true;
        }

        private static Vector2[][] MakeOutlines()
        {
            var outlines = new Vector2[ToolDemo.Pieces.Count][];
            for (var i = 0; i < outlines.Length; i++)
                outlines[i] = System.Array.ConvertAll(ToolDemo.Pieces[i].Polygon, (double2 q) => new Vector2((float)q.x, (float)q.y));
            return outlines;
        }

        // O canvas mistura as cores em sRGB, e o painel, em espaço linear, sairia mais claro: a cor já vai misturada.
        private static Color Over(Color under, Color over, float alpha) => Color.Lerp(under, over, alpha);

        private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
