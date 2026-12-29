using Glasswright.Core.Bench.Geometry;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D02 · formas preenchidas com um pedaço de textura (HTML: clip e drawImage), que o Painter2D não faz: uma malha com a
    /// textura presa ao retângulo dela.
    /// </summary>
    internal static class TexturedShapes
    {
        /// <summary>
        /// Os triângulos de <paramref name="shape"/> levados por <paramref name="move"/>, com a textura esticada em
        /// <paramref name="frame"/> (x, y, largura, altura), nas coordenadas da forma antes de andar.
        /// </summary>
        internal static void Fill(MeshGenerationContext ctx, Texture texture, TriangleMesh shape, double4 frame,
            System.Func<double2, double2> move)
        {
            if (texture == null || shape.Triangles.Length == 0) return;
            var mesh = ctx.Allocate(shape.Vertices.Length, shape.Triangles.Length, texture);
            var region = mesh.uvRegion;
            foreach (var v in shape.Vertices)
            {
                var p = move(v);
                // O v do UI Toolkit sobe; o y do desenho desce.
                var uv = new Vector2((float)((v.x - frame.x) / frame.z), (float)(1 - (v.y - frame.y) / frame.w));
                mesh.SetNextVertex(new Vertex
                {
                    position = new Vector3((float)p.x, (float)p.y, Vertex.nearZ),
                    tint = Color.white,
                    uv = new Vector2(region.x + uv.x * region.width, region.y + uv.y * region.height),
                });
            }
            foreach (var i in shape.Triangles) mesh.SetNextIndex((ushort)i);
        }

        /// <summary>Um retângulo de cantos redondos em leque (HTML: roundRect).</summary>
        internal static TriangleMesh RoundRect(double x, double y, double w, double h, double radius)
        {
            const int steps = 4;
            var n = radius > 0 ? 4 * (steps + 1) : 4;
            var points = new double2[n];
            for (var i = 0; i < n; i++)
            {
                var corner = radius > 0 ? i / (steps + 1) : i;
                double cx = corner == 0 || corner == 3 ? x + radius : x + w - radius, cy = corner < 2 ? y + radius : y + h - radius;
                var a = math.PI_DBL * (1 + corner / 2.0 + (radius > 0 ? i % (steps + 1) / (double)steps / 2 : .25));
                points[i] = new double2(cx + radius * math.cos(a), cy + radius * math.sin(a));
            }
            var triangles = new int[(n - 2) * 3];
            for (var i = 0; i < n - 2; i++)
            {
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }
            return new TriangleMesh(points, triangles);
        }
    }
}
