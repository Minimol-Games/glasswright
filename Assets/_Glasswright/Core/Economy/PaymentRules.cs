using Unity.Mathematics;

namespace Glasswright.Core.Economy
{
    /// <summary>B05 · quanto paga uma encomenda e um pedido avulso. Contas da bancada (A0, Xa) em double.</summary>
    public static class PaymentRules
    {
        /// <summary>Parte fixa da carta. HTML: bancada A0, carta: 12.</summary>
        public const int LetterPart = 12;

        /// <summary>Xelins por peça. HTML: A0, 0,4 × peças.</summary>
        public const double PerPiece = 0.4;

        /// <summary>Xelins por folha suja. HTML: A0, 5 × sujas.</summary>
        public const int PerDirtySheet = 5;

        /// <summary>Xelins por nível acima do 1. HTML: A0, 10 × (nível − 1).</summary>
        public const int PerLevel = 10;

        /// <summary>
        /// Pagamento da encomenda. HTML: bancada A0(enc, peças, sujas):
        /// peças = round(0,4·n·(1 − parcial/100)); total = max(5, round(soma/5)·5);
        /// a diferença do arredondamento entra na parte das peças.
        /// </summary>
        public static OrderPayment OrderPayment(OrderTerms terms, int pieceCount, int dirtySheets)
        {
            var letter = LetterPart;
            var pieces = (int)JsRound(PerPiece * pieceCount * (1 - terms.PartialPercent / 100.0));
            var dirty = PerDirtySheet * dirtySheets;
            var level = PerLevel * math.max(0, (terms.Level == 0 ? 1 : terms.Level) - 1);

            var sum = letter + pieces + dirty + level;
            var total = math.max(5, (int)JsRound(sum / 5.0) * 5);
            pieces += total - sum;

            return new OrderPayment(total, letter, pieces, dirty, level, pieceCount);
        }

        /// <summary>
        /// Quanto a encomenda vai pagar, com o que se sabe agora. HTML: bancada f.pagamento(eid):
        /// com peças na mesa, conta essas peças sem desconto de restauro parcial; senão, o tamanho do registro
        /// (se a escala não é curta); senão, a estimativa pela carta. Com a limpeza feita pela casa, sem as folhas sujas.
        /// </summary>
        /// <param name="skipCleaning">A casa faz a limpeza (oficio.limpeza "pular").</param>
        public static OrderPayment QuotePayment(OrderTerms terms, int? tablePieces, int? recordSize, bool shortScale,
            bool skipCleaning = false)
        {
            var dirty = DirtySheets(terms, skipCleaning);
            if (tablePieces.HasValue)
                return OrderPayment(terms.WithoutPartial(), tablePieces.Value, dirty);

            var pieces = recordSize.HasValue && recordSize.Value != 0 && !shortScale
                ? recordSize.Value
                : EstimatedPieces(terms.LetterCoins);
            return OrderPayment(terms, pieces, dirty);
        }

        /// <summary>
        /// Folhas sujas que o pagamento conta: as do M2, ou 0 com a limpeza feita pela casa. HTML: f.pagamento,
        /// s = opcoes["oficio.limpeza"] === "pular" ? 0 : t.sujas || 0.
        /// </summary>
        public static int DirtySheets(OrderTerms terms, bool skipCleaning) => skipCleaning ? 0 : terms.DirtySheets;

        /// <summary>
        /// Peças estimadas quando ainda não há mesa: round(moedas × 1,6), com 60 moedas se a carta não diz.
        /// HTML: f.pagamento, Math.round((t.moedas || 60) * 1.6).
        /// </summary>
        public static int EstimatedPieces(int letterCoins) => (int)JsRound((letterCoins == 0 ? 60 : letterCoins) * 1.6);

        /// <summary>
        /// Pagamento de um pedido avulso (modo livre): max(15, round((12 + 0,25·tamanho)/5)·5), tamanho 40 se não houver.
        /// HTML: f.pagamentoPedido → Xa(a.tamanho ?? 40).
        /// </summary>
        public static int RequestPayment(int? size) =>
            math.max(15, (int)JsRound((12 + 0.25 * (size ?? 40)) / 5) * 5);

        /// <summary>Math.round do JS = math.floor(x + 0.5) (CONVENCOES §5).</summary>
        private static double JsRound(double x) => math.floor(x + 0.5);

        /// <summary>
        /// O pagamento previsto na ficha da carta, para <paramref name="pieces"/> peças (as de <c>CardPieces</c>), com o
        /// restauro parcial. HTML: NV.pagaPrev → f.pagamento(eid, n) → A0(M2, n, sujas).
        /// </summary>
        public static OrderPayment PreviewPayment(OrderTerms terms, int pieces, bool skipCleaning = false) =>
            OrderPayment(terms, pieces, DirtySheets(terms, skipCleaning));
    }
}
