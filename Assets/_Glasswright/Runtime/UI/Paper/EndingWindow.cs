using UnityEngine;

namespace Glasswright.UI.Paper
{
    /// <summary>E13 · uma das seis janelas da cena final.</summary>
    public sealed class EndingWindow
    {
        public RenderTexture Picture { get; set; }

        /// <summary>Largura e altura do vitral, em qualquer unidade.</summary>
        public Vector2 Size { get; set; }

        /// <summary>A cor do brilho em volta: a da primeira família de vidro (HTML: --c).</summary>
        public Color Glow { get; set; }

        public string Title { get; set; }
        public string Client { get; set; }
    }
}
