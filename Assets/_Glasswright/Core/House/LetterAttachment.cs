namespace Glasswright.Core.House
{
    /// <summary>O papel que vem junto da carta de encomenda na mesa do correio (C11). HTML: correio, n.att.</summary>
    public enum LetterAttachment
    {
        /// <summary>Nada junto (a carta da Ada, as avulsas, os agradecimentos).</summary>
        None,

        /// <summary>O bilhete do Davy, só na carta dos Ellery (drawDavy).</summary>
        DavyNote,

        /// <summary>O esboço da janela com as medidas em branco, nas encomendas da cidade (drawSketch).</summary>
        Sketch,

        /// <summary>A planta azul, nas encomendas por correio (gwPlantaSVG).</summary>
        Plan,
    }
}
