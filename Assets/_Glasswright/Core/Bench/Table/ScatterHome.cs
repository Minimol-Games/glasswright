using System.Collections.Generic;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04 · a casa das peças espalhadas: o zoom em que cabem e onde cada uma fica (HTML: _escolherCasa,
    /// { z, pos }), mais o zoom da mesa grande quando parte delas fica além da tela (HTML: _ftqGrande.zl).
    /// </summary>
    public sealed class ScatterHome
    {
        public ScatterHome(double zoom, IReadOnlyList<PackedPiece> positions, double? bigTableZoom)
        {
            Zoom = zoom;
            Positions = positions;
            BigTableZoom = bigTableZoom;
        }

        /// <summary>Zoom de casa (HTML: z, depois zCasa).</summary>
        public double Zoom { get; }

        /// <summary>Onde cada peça fica, na ordem do empacotador.</summary>
        public IReadOnlyList<PackedPiece> Positions { get; }

        /// <summary>Zoom em que a mesa grande inteira cabe na tela, ou null (HTML: _ftqGrande.zl).</summary>
        public double? BigTableZoom { get; }
    }
}
