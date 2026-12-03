using Glasswright.Core.Bench.Geometry;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · uma pintura do canvas já em malha: a área de um fill ou de um stroke, pintada uma vez com a cor (ou o
    /// gradiente) e recortada pela malha de <see cref="Clip"/>, se houver. Sai do <see cref="ArtPathCanvas"/>.
    /// </summary>
    public sealed class ArtShape
    {
        public ArtShape(TriangleMesh mesh, ArtColor color, ArtGradient gradient, TriangleMesh clip)
        {
            Mesh = mesh;
            Color = color;
            Gradient = gradient;
            Clip = clip;
        }

        /// <summary>A área pintada, em px da arte.</summary>
        public TriangleMesh Mesh { get; }

        /// <summary>A cor, quando não há gradiente.</summary>
        public ArtColor Color { get; }

        /// <summary>O gradiente do preenchimento, ou null.</summary>
        public ArtGradient Gradient { get; }

        /// <summary>A área do recorte ativo (o mesmo objeto para as pinturas do mesmo clip), ou null.</summary>
        public TriangleMesh Clip { get; }
    }
}
