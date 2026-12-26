using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// E02 · o desenho das 14 folhas da Glass Co.: a cor e a textura de cada uma, com o reflexo em diagonal
    /// (HTML: .gl, .gl.catedral, .martelado, .bolhas e .opalescente). O elemento que recebe o desenho fica dentro de um
    /// com overflow escondido.
    /// </summary>
    internal static class GlassSheetArt
    {
        private enum Texture
        {
            Cathedral,
            Hammered,
            Bubbles,
            Opalescent,
        }

        // HTML: Rh, a cor puxada 20% para o cinza (sheets().c) e a textura.
        private static readonly (int Rgb, Texture Texture)[] Sheets =
        {
            (0xEF504B, Texture.Cathedral), (0xEFA43E, Texture.Cathedral), (0xEFD45C, Texture.Hammered),
            (0x4EC67D, Texture.Bubbles), (0x48BFCB, Texture.Cathedral), (0x517EED, Texture.Cathedral),
            (0x9F5FED, Texture.Opalescent), (0xEF6CA2, Texture.Opalescent), (0xEFE4CE, Texture.Opalescent),
            (0x517EED, Texture.Hammered), (0xEFA43E, Texture.Bubbles), (0x4EC67D, Texture.Cathedral),
            (0xEF504B, Texture.Hammered), (0x48BFCB, Texture.Opalescent),
        };

        private const int GlowSegments = 24;

        internal static Color ColorOf(int sheet)
        {
            var c = Sheets[sheet].Rgb;
            return new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
        }

        internal static void Draw(MeshGenerationContext ctx, int sheet)
        {
            var size = ctx.visualElement.layout.size;
            if (sheet < 0 || !(size.x > 0) || !(size.y > 0)) return;
            var p = ctx.painter2D;
            switch (Sheets[sheet].Texture)
            {
                case Texture.Cathedral:
                    for (var x = 0f; x < size.x; x += 29)
                    {
                        Band(p, x, 3, size, White(0.16f));
                        Band(p, x + 11, 2, size, new Color(0, 0, 0, 0.08f));
                    }
                    break;
                case Texture.Hammered:
                    Dots(p, size, new Vector2(11, 11), new Vector2(3.3f, 3.3f), 2.4f, White(0.4f), false);
                    Dots(p, size, new Vector2(13, 13), new Vector2(9.1f, 8.45f), 2.4f, new Color(0, 0, 0, 0.14f), false);
                    break;
                case Texture.Bubbles:
                    Dots(p, size, new Vector2(37, 31), new Vector2(22.5f, 21.5f), 3.7f, White(0.55f), true);
                    Dots(p, size, new Vector2(19, 23), new Vector2(20.5f, 13.5f), 1.7f, White(0.5f), true);
                    break;
                default:
                    Glow(ctx, new Vector2(0.2f, 0.3f), 0.6f, White(0.65f));
                    Glow(ctx, new Vector2(0.8f, 0.75f), 0.55f, White(0.5f));
                    break;
            }
            // HTML: linear-gradient(115deg): o brilho do canto e a faixa.
            Shine(p, size, 0, 0.12f, White(0.42f));
            Shine(p, size, 0.3f, 0.36f, White(0.16f));
        }

        private static Color White(float alpha) => new Color(1, 1, 1, alpha);

        private static void Band(Painter2D p, float x, float width, Vector2 size, Color color) =>
            Fill(p, color, new Vector2(x, 0), new Vector2(x + width, 0), new Vector2(x + width, size.y), new Vector2(x, size.y));

        private static void Dots(Painter2D p, Vector2 size, Vector2 step, Vector2 first, float radius, Color color, bool ring)
        {
            p.fillColor = p.strokeColor = color;
            p.lineWidth = 1.2f;
            p.BeginPath();
            for (var y = first.y - step.y; y < size.y + radius; y += step.y)
            {
                for (var x = first.x - step.x; x < size.x + radius; x += step.x)
                {
                    p.MoveTo(new Vector2(x + radius, y));
                    p.Arc(new Vector2(x, y), radius, 0, 360);
                }
            }
            if (ring) p.Stroke();
            else p.Fill();
        }

        // Um brilho em elipse que some na borda.
        private static void Glow(MeshGenerationContext ctx, Vector2 at, float reach, Color color)
        {
            var size = ctx.visualElement.layout.size;
            var mesh = ctx.Allocate(GlowSegments + 1, GlowSegments * 3);
            var centre = Vector2.Scale(at, size);
            mesh.SetNextVertex(new Vertex { position = new Vector3(centre.x, centre.y, Vertex.nearZ), tint = color });
            var edge = new Color(color.r, color.g, color.b, 0);
            for (var i = 0; i < GlowSegments; i++)
            {
                var a = i * Mathf.PI * 2 / GlowSegments;
                var v = centre + Vector2.Scale(size * reach, new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
                mesh.SetNextVertex(new Vertex { position = new Vector3(v.x, v.y, Vertex.nearZ), tint = edge });
            }
            for (var i = 0; i < GlowSegments; i++)
            {
                mesh.SetNextIndex(0);
                mesh.SetNextIndex((ushort)(1 + i));
                mesh.SetNextIndex((ushort)(1 + (i + 1) % GlowSegments));
            }
        }

        // Uma faixa do gradiente de 115 graus: "from" e "to" são frações do comprimento dele.
        private static void Shine(Painter2D p, Vector2 size, float from, float to, Color color)
        {
            const float angle = 115 * Mathf.Deg2Rad;
            var along = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
            var across = new Vector2(-along.y, along.x) * (size.x + size.y);
            var length = size.x * Mathf.Abs(along.x) + size.y * Mathf.Abs(along.y);
            var start = size / 2 - along * length / 2;
            var a = start + along * (from * length);
            var b = start + along * (to * length);
            Fill(p, color, a - across, a + across, b + across, b - across);
        }

        private static void Fill(Painter2D p, Color color, params Vector2[] points)
        {
            p.fillColor = color;
            p.BeginPath();
            p.MoveTo(points[0]);
            for (var i = 1; i < points.Length; i++) p.LineTo(points[i]);
            p.ClosePath();
            p.Fill();
        }
    }
}
