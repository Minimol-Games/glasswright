namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D10 · o objetivo do tutorial da montagem (HTML: X4, .t06-objetivo, ligado pelo na no fim do preparar): "Arraste as
    /// peças para a moldura…", centrado a 100 px do topo da tela da mesa (o .ftxA-preso com !important vence o top que o
    /// ftxA_posObj calcula). Aparece na mesa do tutorial (HTML: ftxTut) com nenhuma peça feita, se o objetivo ainda não
    /// foi visto e não foi dispensado; some ao pegar uma peça (HTML: Q7, que também o dispensa até a mesa fechar), ao
    /// ligar ou desligar um filtro (HTML: T) e no encaixe (HTML: is), que é o único que o marca como visto e diz "Isso.".
    /// Como pegar vem antes de encaixar, no HTML o encaixe quase nunca o acha aberto.
    /// </summary>
    public sealed class TableObjective
    {
        /// <summary>O topo do objetivo na tela da mesa (HTML: .t06-objetivo.ftxA-preso, top: 100px).</summary>
        public const double Top = 100;

        /// <summary>A largura máxima do texto (HTML: max-width: 760px).</summary>
        public const double MaxWidth = 760;

        private bool _off;

        /// <summary>O objetivo está na tela.</summary>
        public bool Visible { get; private set; }

        /// <summary>
        /// O fim do preparar (HTML: na): mostra na mesa do tutorial, com o objetivo não visto, nenhuma peça feita e sem
        /// ter sido dispensado.
        /// </summary>
        public void Show(bool tutorial, bool seen, int done)
        {
            if (!tutorial || seen || done > 0 || _off) return;
            Visible = true;
        }

        /// <summary>Pegar peças (HTML: Q7): esconde e dispensa até a mesa fechar.</summary>
        public void Grab()
        {
            Visible = false;
            _off = true;
        }

        /// <summary>Ligar ou desligar um filtro (HTML: T, v.filtro && !X4.hidden): só esconde.</summary>
        public void Hide() => Visible = false;

        /// <summary>
        /// Uma peça a mais no lugar (HTML: is, X4.hidden || …): com o objetivo na tela, esconde e devolve true, para quem
        /// chama marcar o objetivo como visto (HTML: f.s.flags.objetivoVisto) e escrever "Isso." na peça (ftxA_isso).
        /// </summary>
        public bool Placed()
        {
            if (!Visible) return false;
            Visible = false;
            return true;
        }
    }
}
