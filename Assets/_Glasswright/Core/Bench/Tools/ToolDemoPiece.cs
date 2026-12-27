using Unity.Mathematics;

namespace Glasswright.Core.Bench.Tools
{
    /// <summary>E05, E08 · uma peça do vitral das demonstrações (HTML: mkPieces). As medidas são em px do desenho.</summary>
    public sealed class ToolDemoPiece
    {
        internal ToolDemoPiece(double2[] polygon, double2 home, int color, int kind, bool lead, double2 scatter, double rotation)
        {
            Polygon = polygon;
            Home = home;
            Color = color;
            Kind = kind;
            Lead = lead;
            Scatter = scatter;
            Rotation = rotation;
        }

        /// <summary>O contorno em volta do centro (HTML: poly).</summary>
        public double2[] Polygon { get; }

        /// <summary>O centro no vitral montado (HTML: hx, hy).</summary>
        public double2 Home { get; }

        /// <summary>A cor na paleta: rubi, âmbar, verde, azul, claro (HTML: col, PAL).</summary>
        public int Color { get; }

        /// <summary>0 canto, 1 borda, 2 miolo (HTML: kind).</summary>
        public int Kind { get; }

        /// <summary>Tem muito chumbo (HTML: lead).</summary>
        public bool Lead { get; }

        /// <summary>O lugar solto na mesa, de 0 a 1 (HTML: sx, sy).</summary>
        public double2 Scatter { get; }

        /// <summary>O giro da peça solta, em radianos (HTML: rot).</summary>
        public double Rotation { get; }
    }
}
