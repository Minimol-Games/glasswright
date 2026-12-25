using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.Notebook
{
    /// <summary>
    /// E07 · a aba Cartas lidas do caderno: as cartas guardadas, da mais nova à mais antiga, e as que ainda têm a marca
    /// de nova. HTML: SCR.cad cartas, lido, marca e pgCar. Os bilhetes da Ada pela casa (bil:) ainda não estão no porte.
    /// </summary>
    public static class LettersPage
    {
        private const string AdaNote = "carta";

        /// <summary>As cartas guardadas; as do mesmo dia ficam na ordem em que o HTML as junta.</summary>
        public static List<NotebookLetter> Kept(GameState s, IGameContent c)
        {
            var list = new List<NotebookLetter>();
            foreach (var id in c.OrderSequence)
            {
                if (!s.Orders.Has(id)) continue;
                // A carta de encomenda por ler não entra; a guardada no quadro já foi lida.
                if (s.Orders[id] == OrderStage.Letter && !(s.Glass != null && s.Glass.Guarded.Contains(id))) continue;
                list.Add(new NotebookLetter(NotebookLetterKind.Order, id, ArrivalDay(s, c, id)));
                if (s.Receipts.ContainsKey(id)) list.Add(new NotebookLetter(NotebookLetterKind.Payment, id, DayAfterDelivery(s, id)));
            }
            foreach (var w in s.Wall)
                if (!w.IsPhoto) list.Add(new NotebookLetter(NotebookLetterKind.Thanks, w.OrderId, DayAfterDelivery(s, w.OrderId)));
            foreach (var k in s.KeptLetters) list.Add(new NotebookLetter(NotebookLetterKind.Loose, k.LetterId, k.Day));
            if (s.Notes.Contains(AdaNote)) list.Add(new NotebookLetter(NotebookLetterKind.Ada, null, 1));
            return list.OrderByDescending(l => l.Day ?? 0).ToList(); // ordenação estável, como a do HTML
        }

        /// <summary>
        /// A data da carta de encomenda: o dia em que a anterior foi entregue, quando a bancada a libera (HTML: chegouDia).
        /// </summary>
        public static int? ArrivalDay(GameState s, IGameContent c, string orderId)
        {
            string before = null;
            foreach (var id in c.OrderSequence)
            {
                if (id == orderId) break;
                before = id;
            }
            if (before == null) return 1;
            return s.DispatchDay.TryGetValue(before, out var day) ? day : (int?)null;
        }

        /// <summary>
        /// Na primeira vez que o caderno abre, só as cartas de hoje ficam com a marca de nova (HTML: open, de.cadLido).
        /// </summary>
        public static void Open(GameState s, IGameContent c)
        {
            if (s.LettersSeen != null) return;
            s.LettersSeen = Kept(s, c).Where(l => l.Day != s.Day).Select(l => l.Key).ToList();
        }

        public static bool IsNew(GameState s, NotebookLetter letter) => s.LettersSeen == null || !s.LettersSeen.Contains(letter.Key);

        public static int NewCount(GameState s, IGameContent c) => Kept(s, c).Count(l => IsNew(s, l));

        /// <summary>Tira a marca de nova; devolve se mudou (HTML: marca).</summary>
        public static bool MarkSeen(GameState s, NotebookLetter letter)
        {
            if (!IsNew(s, letter)) return false;
            (s.LettersSeen ??= new List<string>()).Add(letter.Key);
            return true;
        }

        /// <summary>A primeira linha visível, com a escolhida no meio da janela quando dá (HTML: i0).</summary>
        public static int FirstVisible(int count, int selected, int visible) =>
            Math.Max(0, Math.Min(selected - visible / 2, count - visible));

        private static int? DayAfterDelivery(GameState s, string orderId) =>
            orderId != null && s.DispatchDay.TryGetValue(orderId, out var day) ? day + 1 : (int?)null;
    }
}
