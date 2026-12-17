using System.Collections.Generic;
using Glasswright.Core.Bench.Rendering;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// Monta os quads das formas do canvas (<see cref="CanvasShape"/>) para o shader CanvasShapes: um quad por forma, no
    /// mundo da mesa (px, y para cima), com tudo o que o shader precisa nos oito canais de uv. A linha quebrada vira um
    /// segmento de pontas redondas por trecho (traço) ou um triângulo por leque (preenchimento). Os índices vão para a
    /// lista de <see cref="Indices"/>, que o dono troca para separar os submeshes. Usado pelas camadas da solda e das
    /// mãos dos gestos.
    /// </summary>
    public sealed class CanvasShapeMesh
    {
        // A borda em volta da forma, em px da mesa, para o antisserrilhado.
        private const float Pad = 3;

        // Bits do tipo no shader (ver CanvasShapes.shader): 0–4 o tipo, 8 traço, 16 lighter, 32 ponta redonda.
        private const int KindTriangle = 4, StrokeBit = 8, LighterBit = 16, RoundBit = 32;

        public CanvasShapeMesh()
        {
            for (var i = 0; i < Uv.Length; i++) Uv[i] = new List<Vector4>();
        }

        public List<Vector3> Positions { get; } = new List<Vector3>();

        /// <summary>Os oito canais de uv, um <see cref="Vector4"/> por vértice em cada.</summary>
        public List<Vector4>[] Uv { get; } = new List<Vector4>[8];

        /// <summary>Para onde vão os índices das próximas formas.</summary>
        public List<int> Indices { get; set; }

        /// <summary>Esvazia os vértices (as listas de índices são do dono).</summary>
        public void Clear()
        {
            Positions.Clear();
            foreach (var uv in Uv) uv.Clear();
        }

        /// <summary>
        /// A forma <paramref name="s"/>, com os pontos da linha quebrada em <paramref name="points"/>. A rede acesa
        /// (<see cref="CanvasShapeKind.NetworkLight"/>) não é daqui: devolve false para o dono desenhar.
        /// </summary>
        public bool Add(CanvasShape s, IReadOnlyList<double2> points)
        {
            var half = s.Stroke ? s.LineWidth / 2 : 0;
            var bits = (s.Stroke ? StrokeBit : 0) + (s.Lighter ? LighterBit : 0);
            var u2 = new Vector4((float)s.Angles.x, (float)s.Angles.y, (float)s.Alpha, 0);
            switch (s.Kind)
            {
                case CanvasShapeKind.NetworkLight:
                    return false;
                case CanvasShapeKind.Line:
                    Quad(math.min(s.Center, s.End) - half, math.max(s.Center, s.End) + half, s.Center,
                        (int)s.Kind + bits, s.LineWidth, default, 0, u2, s.End - s.Center, s.Paint);
                    break;
                case CanvasShapeKind.RoundRect:
                {
                    var r = math.length(s.Radii) + half;
                    u2.x = (float)s.CornerRadius;
                    Quad(s.Center - r, s.Center + r, s.Center, (int)s.Kind + bits, s.LineWidth, s.Radii, s.Rotation, u2,
                        default, s.Paint);
                    break;
                }
                case CanvasShapeKind.Path when s.Stroke:
                {
                    var segments = s.Closed ? s.PointCount : s.PointCount - 1;
                    for (var k = 0; k < segments; k++)
                    {
                        var a = points[s.PointStart + k];
                        var b = points[s.PointStart + (k + 1) % s.PointCount];
                        Quad(math.min(a, b) - half, math.max(a, b) + half, a, (int)CanvasShapeKind.Line + bits + RoundBit,
                            s.LineWidth, default, 0, u2, b - a, s.Paint);
                    }
                    break;
                }
                case CanvasShapeKind.Path:
                {
                    var o = points[s.PointStart];
                    for (var k = 1; k + 1 < s.PointCount; k++)
                    {
                        var a = points[s.PointStart + k];
                        var b = points[s.PointStart + k + 1];
                        // O triângulo leva o segundo e o terceiro vértice em u3 (a partir do primeiro); só cor sólida.
                        var u3 = new Vector4((float)(a.x - o.x), (float)(a.y - o.y), (float)(b.x - o.x), (float)(b.y - o.y));
                        Quad(math.min(o, math.min(a, b)), math.max(o, math.max(a, b)), o, KindTriangle + bits, 0, default,
                            0, u2, default, s.Paint, u3);
                    }
                    break;
                }
                default:
                {
                    var r = math.max(s.Radii.x, s.Radii.y) + half;
                    Quad(s.Center - r, s.Center + r, s.Center, (int)s.Kind + bits, s.LineWidth, s.Radii, s.Rotation, u2,
                        default, s.Paint);
                    break;
                }
            }
            return true;
        }

        // O quad de min a max (px da mesa), com tudo o que o shader precisa em cada vértice, relativo a origin.
        private void Quad(double2 min, double2 max, double2 origin, int flags, double width, double2 radii,
            double rotation, Vector4 u2, double2 end, CanvasPaint p, Vector4? triangle = null)
        {
            min -= Pad;
            max += Pad;
            var stops = p.IsGradient ? p.StopCount : 0;
            u2.w = stops;
            var mid = stops == 3 ? (float)p.Stop(1).Offset : .5f;
            var c0 = p.IsGradient ? p.Center0 - origin : default;
            var c1 = p.IsGradient ? p.Center1 - origin : default;
            var u1 = new Vector4((float)width, (float)radii.x, (float)radii.y, (float)rotation);
            var u3 = triangle ?? new Vector4((float)end.x, (float)end.y, (float)c0.x, (float)c0.y);
            var u4 = new Vector4((float)c1.x, (float)c1.y, (float)p.Radius0, (float)p.Radius1);
            var u5 = Color(p.IsGradient ? p.Stop(0).Color : p.Color);
            // Com duas paradas a segunda é a última; com três, a do meio (u7 leva a última).
            var u6 = p.IsGradient ? Color(p.Stop(1).Color) : Vector4.zero;
            var u7 = p.IsGradient && stops == 3 ? Color(p.Stop(2).Color) : u6;

            var first = Positions.Count;
            for (var k = 0; k < 4; k++)
            {
                var corner = new double2(k == 1 || k == 2 ? max.x : min.x, k >= 2 ? max.y : min.y);
                // O mundo da Unity tem y para cima; a mesa, para baixo.
                Positions.Add(new Vector3((float)corner.x, (float)-corner.y, 0));
                var local = corner - origin;
                Uv[0].Add(new Vector4((float)local.x, (float)local.y, flags, mid));
                Uv[1].Add(u1);
                Uv[2].Add(u2);
                Uv[3].Add(u3);
                Uv[4].Add(u4);
                Uv[5].Add(u5);
                Uv[6].Add(u6);
                Uv[7].Add(u7);
            }
            Indices.Add(first);
            Indices.Add(first + 2);
            Indices.Add(first + 1);
            Indices.Add(first);
            Indices.Add(first + 3);
            Indices.Add(first + 2);
        }

        /// <summary>Bytes sRGB em 0–1 e o alfa; os shaders fazem a conta como o canvas e convertem no fim.</summary>
        public static Vector4 Color(ArtColor c) =>
            new Vector4((float)(c.R / 255), (float)(c.G / 255), (float)(c.B / 255), (float)c.A);
    }
}
