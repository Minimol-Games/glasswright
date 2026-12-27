using UnityEngine;

namespace Glasswright.UI.Paper
{
    /// <summary>E13 · tudo o que a primeira página da Gazeta mostra, já em texto (HTML: GW94.gzHtml).</summary>
    public sealed class GazettePage
    {
        public string Extra { get; set; }
        public string Name { get; set; }
        public string Motto { get; set; }
        public string Town { get; set; }
        public string Date { get; set; }
        public string Price { get; set; }

        /// <summary>A linha acima da manchete.</summary>
        public string Kicker { get; set; }

        public string Headline { get; set; }
        public string Opening { get; set; }

        /// <summary>A fala do vizinho.</summary>
        public string Quote { get; set; }

        public string TitleHeading { get; set; }
        public string TitleName { get; set; }

        /// <summary>O vitral da gravura; null esconde a figura.</summary>
        public RenderTexture Engraving { get; set; }

        /// <summary>Largura e altura da janela, em metros.</summary>
        public Vector2 EngravingSize { get; set; }

        public string EngravingCaption { get; set; }

        /// <summary>As notas do rodapé, em duas colunas.</summary>
        public string[] Notes { get; set; }

        public string Button { get; set; }
    }
}
