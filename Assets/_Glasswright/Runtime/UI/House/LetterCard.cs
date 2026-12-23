using System.Collections.Generic;
using Glasswright.Core.House;

namespace Glasswright.UI.House
{
    /// <summary>
    /// Os textos da ficha presa com clipe na carta de encomenda, já formatados. HTML: NV.fichaLetter (l1, l2) e
    /// NV.vidLetter (o bloco de vidro).
    /// </summary>
    public sealed class LetterCard
    {
        /// <summary>"Padaria da Lucy · janela retangular" ou "Brackenford · planta anexa" (bold 24px).</summary>
        public string Line1 { get; set; } = "";

        /// <summary>"Paga 30 xelins na entrega" (24px).</summary>
        public string Line2 { get; set; } = "";

        public OrderCardGlass Glass { get; set; }

        /// <summary>"Vidro necessário" (bold 22px), nos modos ligado e tranquilo.</summary>
        public string GlassTitle { get; set; } = "";

        /// <summary>"✓ Vidro: tem tudo na estante." ou o texto do modo tranquilo (italic 22px).</summary>
        public string GlassNote { get; set; } = "";

        /// <summary>As famílias do vidro necessário, no modo ligado com falta.</summary>
        public IReadOnlyList<LetterCardColumn> Columns { get; set; } = new LetterCardColumn[0];
    }
}
