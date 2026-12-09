namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D07 · as máscaras do raster do pó de giz, a ,4 do tabuleiro: o chumbo, o que fica fora da silhueta e o alfa da
    /// silhueta borrada. HTML: mL, mO e blur do gwPoPrepara (canvas lidos com getImageData).
    /// </summary>
    internal readonly struct PolishMasks
    {
        public PolishMasks(bool[] lead, bool[] outside, byte[] blur)
        {
            Lead = lead;
            Outside = outside;
            Blur = blur;
        }

        /// <summary>O pixel está sob o traço do chumbo (HTML: mL, alfa &gt; 110).</summary>
        public bool[] Lead { get; }

        /// <summary>O pixel está fora da silhueta (HTML: mO, alfa da silhueta ≤ 110).</summary>
        public bool[] Outside { get; }

        /// <summary>O alfa da silhueta com o blur de 28 px do tabuleiro (HTML: blur, filter blur(11,2px)).</summary>
        public byte[] Blur { get; }
    }
}
