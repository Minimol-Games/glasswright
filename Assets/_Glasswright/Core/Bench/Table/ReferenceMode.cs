namespace Glasswright.Core.Bench.Table
{
    /// <summary>D08 · como a referência aparece na mesa (HTML: mesa.referencia e refModo).</summary>
    public enum ReferenceMode
    {
        /// <summary>Sem referência (HTML: "desligada"; refModo null).</summary>
        Off,

        /// <summary>O desenho do vitral a 25% sobre o tabuleiro (HTML: "mesa").</summary>
        Table,

        /// <summary>O desenho num cartão no canto da mesa (HTML: "janela").</summary>
        Window,
    }
}
