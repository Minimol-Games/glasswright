namespace Glasswright.Core.House
{
    /// <summary>
    /// Ids das telas 3D da casa, os mesmos do HTML (chaves de <c>cr</c> e <c>station.to</c> das estações "screen").
    /// HTML: ln("correio", …).
    /// </summary>
    public static class ScreenIds
    {
        /// <summary>Correspondência (V03), aberta pela estação "cor" da loja.</summary>
        public const string Mail = "correio";

        /// <summary>Mapa de Merrowby (V22), aberto pela porta da rua e pelo portão do pátio.</summary>
        public const string Map = "mapa";

        /// <summary>Visita ao cliente (V04), aberta pelo alfinete do cliente no mapa.</summary>
        public const string Visit = "visita";

        /// <summary>Medir a janela (V05), aberta pela janela quebrada da visita.</summary>
        public const string Measure = "medicao";

        /// <summary>Instalação e revelação (V07), aberta pelo alfinete do cliente com o caixote na carroça.</summary>
        public const string Install = "instal";

        /// <summary>Gramofone (V02z), aberto pela estação "vit" da loja.</summary>
        public const string Gramophone = "vitrola";

        /// <summary>Parede de memórias (V13), aberta pela estação "mem" da loja.</summary>
        public const string Memories = "memorias";
    }
}
