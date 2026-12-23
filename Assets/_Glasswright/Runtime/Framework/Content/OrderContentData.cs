using System;

namespace Glasswright.Framework.Content
{
    /// <summary>Os dados de uma encomenda (HTML: M2[eid] e VIDSPLIT), como o importador os gera.</summary>
    [Serializable]
    public sealed class OrderContentData
    {
        public string Id;

        /// <summary>Presencial, com visita (HTML: NV.cidade).</summary>
        public bool City;

        public int LetterCoins;
        public int Level;
        public int DirtySheets;
        public int PartialPercent;
        public int Prestige;
        public string Cut;
        public int NominalSize;

        /// <summary>Peças da ficha da carta: Z2.v10.alvo, ou o tamanho (HTML: NV.pagaPrev).</summary>
        public int CardPieces;

        /// <summary>O vitral, em maiúsculas (V01…, B01).</summary>
        public string StainedGlass;

        /// <summary>O cômodo do cliente; vazio quando o HTML não tem.</summary>
        public string Room;

        /// <summary>O vidro que a encomenda pede (NV.vidNeed), já calculado da área e da repartição.</summary>
        public FamilyAmountData[] GlassNeed = new FamilyAmountData[0];
    }
}
