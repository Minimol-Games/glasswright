namespace Glasswright.Core.House
{
    /// <summary>E06 · em que pé está uma prancha da estante (HTML: SCR.pran, estadoEnc e estadoGal).</summary>
    public enum BoardShelfPlace
    {
        /// <summary>A prancha nova, ainda por escolher.</summary>
        None,

        /// <summary>Encomenda sem a janela medida.</summary>
        MeasureFirst,

        /// <summary>Na mesa de montagem.</summary>
        OnTable,

        /// <summary>Encomenda montada, a caminho do caixote.</summary>
        OrderBuilt,

        /// <summary>Prancha da galeria pronta, por levar ao caixote.</summary>
        ReadyForTheCrate,

        InTheCrate,

        /// <summary>Na estante, com o vidro já separado.</summary>
        WaitingForTheTable,

        /// <summary>Na estante, e o vidro que faltava chegou.</summary>
        GlassArrived,

        /// <summary>Falta vidro, e há vidro a caminho.</summary>
        GlassOnTheWay,

        ShortOfGlass,
    }
}
