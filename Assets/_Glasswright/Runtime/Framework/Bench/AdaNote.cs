using System.Collections.Generic;
using Glasswright.Core.Bench.Tools;
using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D10 · o bilhete da Ada que apresenta uma ferramenta na mesa (HTML: ftxA_mostrarTag, ftx_tag com balanca
    /// ftxA-lado, ftxA_posTag): o texto ada.&lt;id&gt;, as teclas do grupo e onde ele fica.
    /// </summary>
    public sealed class AdaNote
    {
        /// <summary>O id do bilhete (<see cref="ToolIntro.TagId"/>; o texto é bench.ada.&lt;id&gt;).</summary>
        public string Id { get; set; }

        /// <summary>Os botões do grupo, cujas teclas o bilhete mostra (HTML: k10; vazio no pano).</summary>
        public IReadOnlyList<BenchTool> Keys { get; set; } = new BenchTool[0];

        /// <summary>
        /// O botão ao lado do qual o bilhete fica, 48 px à direita e 4 px acima (HTML: ftxA_posTag); null usa
        /// <see cref="Point"/>.
        /// </summary>
        public BenchTool? Button { get; set; }

        /// <summary>O canto do bilhete em px da tela de 1920 × 1080, quando não há botão (HTML: o pano, ao lado da bandeja).</summary>
        public Vector2 Point { get; set; }
    }
}
