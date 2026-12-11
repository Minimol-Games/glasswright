using Glasswright.Core.Bench.Cuts;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D08 · o que as sugestões de montes leem de uma peça de vidro além da cor (HTML: l6 e os campos da peça):
    /// etiqueta, duas cores, detalhe, figura, abas e tamanho.
    /// </summary>
    public sealed class PieceTraitsForPiles
    {
        /// <summary>Nada: as tiras de chumbo e as peças feitas à mão nos testes.</summary>
        public static readonly PieceTraitsForPiles None =
            new PieceTraitsForPiles(null, false, false, false, null, PieceShape.Wide);

        public PieceTraitsForPiles(string tag, bool mixed, bool detail, bool figure, int? tabs, PieceShape form)
        {
            Tag = tag;
            Mixed = mixed;
            Detail = detail;
            Figure = figure;
            Tabs = tabs;
            Form = form;
        }

        public string Tag { get; }
        public bool Mixed { get; }
        public bool Detail { get; }
        public bool Figure { get; }
        public int? Tabs { get; }
        public PieceShape Form { get; }
    }
}
