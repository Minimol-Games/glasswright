using System;
using Glasswright.Core.Bench.Table;
using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D11 · a seta da rolagem pela borda e o mapa da mesa grande (HTML: .ftq-seta e .ftq-mapa). Implementado pela UI.
    /// </summary>
    public interface IBenchMap
    {
        /// <summary>Põe a seta (px lógicos de 1920 × 1080); opacidade 0 a esconde.</summary>
        void ShowArrow(EdgeArrow arrow);

        /// <summary>Desenha o mapa (px do canvas de 280 × 180); null o esconde.</summary>
        void ShowMap(MinimapPicture picture);

        /// <summary>Clique ou arrasto no mapa, no ponto do canvas de 280 × 180 (HTML: ir2).</summary>
        event Action<Vector2> MapPressed;
    }
}
