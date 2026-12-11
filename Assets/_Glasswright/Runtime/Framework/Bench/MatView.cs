using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D08 · um tapete de feltro como a mesa o desenha (HTML: _desenharTapetes), em px do canvas lógico de 1920 × 1080
    /// (y para baixo), com a câmera já aplicada.
    /// </summary>
    public readonly struct MatView
    {
        public MatView(string pileId, Rect body, Rect handle, float zoom, string swatch, int pattern, int count,
            bool hover)
        {
            PileId = pileId;
            Body = body;
            Handle = handle;
            Zoom = zoom;
            Swatch = swatch;
            Pattern = pattern;
            Count = count;
            Hover = hover;
        }

        public string PileId { get; }

        /// <summary>O tapete: x, y, largura e altura no canvas.</summary>
        public Rect Body { get; }

        /// <summary>A aba com o nome: x, y, largura e altura no canvas (HTML: alca).</summary>
        public Rect Handle { get; }

        /// <summary>O zoom da câmera: o desenho do feltro e os cantos andam com ele (HTML: o canvas em escala z).</summary>
        public float Zoom { get; }

        /// <summary>A cor do monte, em hex (HTML: cor || "#8A7A66").</summary>
        public string Swatch { get; }

        /// <summary>O desenho do monte, 0 a 6; 7 é liso (HTML: padrao ?? 7).</summary>
        public int Pattern { get; }

        /// <summary>Quantas peças estão no tapete (HTML: pecasNoTapete).</summary>
        public int Count { get; }

        /// <summary>O ponteiro está sobre a aba (HTML: alcaHover).</summary>
        public bool Hover { get; }
    }
}
