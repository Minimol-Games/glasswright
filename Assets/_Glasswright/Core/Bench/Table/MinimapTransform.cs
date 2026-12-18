using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>D11 · do mundo da mesa para o canvas do mapa: mapa = mundo · escala + deslocamento (HTML: Ftq.mapaT).</summary>
    public readonly struct MinimapTransform
    {
        public MinimapTransform(double scale, double offsetX, double offsetY)
        {
            Scale = scale;
            OffsetX = offsetX;
            OffsetY = offsetY;
        }

        public double Scale { get; }
        public double OffsetX { get; }
        public double OffsetY { get; }

        /// <summary>Do mundo da mesa para o canvas.</summary>
        public double2 ToMap(double2 world) => new double2(OffsetX + world.x * Scale, OffsetY + world.y * Scale);

        /// <summary>Do canvas para o mundo da mesa (HTML: ir2, wx e wy).</summary>
        public double2 ToWorld(double2 map) => new double2((map.x - OffsetX) / Scale, (map.y - OffsetY) / Scale);

        /// <summary>Um retângulo do mundo (x, y, largura, altura) no canvas.</summary>
        public double4 MapRect(double4 world) =>
            new double4(OffsetX + world.x * Scale, OffsetY + world.y * Scale, world.z * Scale, world.w * Scale);
    }
}
