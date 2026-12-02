using Unity.Mathematics;

namespace Glasswright.Core.Bench.Geometry
{
    /// <summary>Malha de triângulos em px do desenho: vértices e trios de índices. A view converte para Mesh.</summary>
    public sealed class TriangleMesh
    {
        public TriangleMesh(double2[] vertices, int[] triangles)
        {
            Vertices = vertices;
            Triangles = triangles;
        }

        public double2[] Vertices { get; }

        /// <summary>Índices em <see cref="Vertices"/>, três por triângulo, anti-horários no plano (x, y).</summary>
        public int[] Triangles { get; }
    }
}
