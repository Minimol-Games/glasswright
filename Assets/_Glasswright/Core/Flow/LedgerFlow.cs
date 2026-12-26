using System.Collections.Generic;
using Glasswright.Core.State;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// B15 · livro-caixa do caderno: cada entrada e saída da lata, com dia, motivo e saldo. HTML: GWL8 CX (L18672).
    /// O HTML confere a lata a cada 0,9 s e infere o motivo; aqui cada regra que mexe na lata registra a linha na hora,
    /// com o motivo que o HTML inferiria (recibo novo → encomendas; vale da galeria; disco pedido; senão "Compra").
    /// </summary>
    public static class LedgerFlow
    {
        /// <summary>O livro guarda só as últimas 60 linhas (HTML: l.length > 60 → splice).</summary>
        public const int MaxEntries = 60;

        /// <summary>
        /// Registra uma mudança da lata que já aconteceu (<paramref name="amount"/> já está em <c>s.Coins</c>).
        /// No 1º registro com xelins na lata, abre o livro ("A lata da Ada" no dia 1, "Saldo anterior" depois). Se o
        /// livro não bate com a lata, acerta antes, sem inventar motivo ("Acerto da lata"). HTML: CX.ini, CX.olha.
        /// </summary>
        public static void Record(GameState s, int amount, LedgerReason reason, List<string> ids = null, string family = null,
            double squareMeters = 0, int sheet = -1)
        {
            if (amount == 0) return;
            var day = s.Day < 1 ? 1 : s.Day;
            var before = s.Coins - amount;

            if (s.Ledger.Count == 0 && before > 0)
                Add(s, new LedgerEntry { Day = day, Reason = day <= 1 ? LedgerReason.AdaTin : LedgerReason.PreviousBalance, Amount = before, Balance = before });

            var last = s.Ledger.Count == 0 ? 0 : s.Ledger[s.Ledger.Count - 1].Balance;
            if (last != before)
                Add(s, new LedgerEntry { Day = day, Reason = LedgerReason.TinAdjustment, Amount = before - last, Balance = before });

            Add(s, new LedgerEntry
            {
                Day = day, Reason = reason, Amount = amount, Balance = s.Coins,
                Ids = ids == null ? null : new List<string>(ids), Family = family, SquareMeters = squareMeters, Sheet = sheet,
            });
        }

        private static void Add(GameState s, LedgerEntry e)
        {
            s.Ledger.Add(e);
            if (s.Ledger.Count > MaxEntries) s.Ledger.RemoveRange(0, s.Ledger.Count - MaxEntries);
        }
    }
}
