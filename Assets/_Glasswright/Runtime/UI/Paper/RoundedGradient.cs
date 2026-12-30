using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>Um retângulo de cantos redondos com degradê de cima para baixo (HTML: linear-gradient), que o USS não tem.</summary>
    internal static class RoundedGradient
    {
        private const int Steps = 12; // pontos por quarto de volta

        /// <summary>O contorno de <paramref name="box"/>, com um raio de cada lado.</summary>
        internal static Vector2[] Outline(Rect box, float left, float right)
        {
            var points = new Vector2[4 * (Steps + 1)];
            var n = 0;
            for (var corner = 0; corner < 4; corner++)
            {
                var atLeft = corner is 0 or 3;
                var atTop = corner < 2;
                var radius = atLeft ? left : right;
                var center = new Vector2(atLeft ? box.xMin + radius : box.xMax - radius, atTop ? box.yMin + radius : box.yMax - radius);
                for (var i = 0; i <= Steps; i++)
                {
                    var a = Mathf.PI * (1 + (corner + i / (float)Steps) / 2);
                    points[n++] = center + radius * new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                }
            }
            return points;
        }

        /// <summary>Preenche o contorno, de <paramref name="from"/> no alto a <paramref name="to"/> no pé.</summary>
        internal static void Fill(MeshGenerationContext ctx, Vector2[] outline, float top, float bottom, Color from, Color to)
        {
            var mesh = ctx.Allocate(outline.Length + 1, outline.Length * 3);
            var middle = Vector2.zero;
            foreach (var p in outline) middle += p / outline.Length;
            Put(middle);
            foreach (var p in outline) Put(p);
            for (var i = 0; i < outline.Length; i++)
            {
                mesh.SetNextIndex(0);
                mesh.SetNextIndex((ushort)(i + 1));
                mesh.SetNextIndex((ushort)((i + 1) % outline.Length + 1));
            }

            void Put(Vector2 p) => mesh.SetNextVertex(new Vertex
            {
                position = new Vector3(p.x, p.y, Vertex.nearZ),
                tint = Color.Lerp(from, to, Mathf.InverseLerp(top, bottom, p.y)),
            });
        }
    }
}
