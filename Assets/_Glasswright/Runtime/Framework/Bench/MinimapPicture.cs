using System.Collections.Generic;
using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D11 · o que o mapa da mesa grande desenha, em px do canvas de 280 × 180 (HTML: ftq_mapa): o tabuleiro, o âmbar do
    /// progresso por cima dele (opacidade; 0 sem), as peças soltas e o retângulo da tela.
    /// </summary>
    public sealed class MinimapPicture
    {
        public Rect Board { get; set; }
        public float Glow { get; set; }
        public List<Vector2> Pieces { get; } = new List<Vector2>();
        public Rect View { get; set; }
    }
}
