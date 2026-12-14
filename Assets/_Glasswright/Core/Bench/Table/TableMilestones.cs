using System.Linq;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D10 · os marcos do montar (HTML: is e M5, no passo da mesa em "montar"): a cada peça a mais no lugar, a borda
    /// completa (uma vez, se a mesa tem borda e ela não começou completa) ou, senão, o primeiro dos quartos (¾, ½, ¼) que
    /// a fração das peças soltas no lugar alcançou; um marco por encaixe. Alcançar ¾ ou ½ marca os quartos de baixo
    /// junto, então pular de menos de ½ para ¾ não escreve "Metade". O encaixe que completa a mesa não conta.
    /// </summary>
    public sealed class TableMilestones
    {
        /// <summary>A borda escreve depois de ,35 s e fica 1,8 s (HTML: setTimeout 350, ftxA_marco(…, 1800)).</summary>
        public const double BorderDelay = .35, BorderTime = 1.8;

        /// <summary>A metade escreve na hora e fica 1 s (HTML: ftxA_marco(…, 1e3)).</summary>
        public const double HalfTime = 1;

        private readonly BenchTable _table;
        private int _done;
        private bool _border, _quarter, _half, _threeQuarters;

        /// <summary>
        /// Começa com o que a mesa já tem: as peças no lugar contam como feitas (HTML: O7 = v.feitas) e a borda que já
        /// está completa não escreve (HTML: M5.borda = todas as de borda no lugar).
        /// </summary>
        public TableMilestones(BenchTable table)
        {
            _table = table;
            _done = Done(table);
            _border = table.Pieces.Where(p => p.Shape.Border).All(p => p.Placed);
        }

        /// <summary>
        /// O último <see cref="Check"/> achou peças a mais no lugar com a mesa ainda incompleta (HTML: is passa do
        /// !A || v.completo): o passo em que o objetivo aberto se fecha.
        /// </summary>
        public bool Advanced { get; private set; }

        /// <summary>As peças soltas no lugar, sem as fixas do restauro (HTML: v.feitas).</summary>
        public static int Done(BenchTable table)
        {
            var n = 0;
            foreach (var p in table.Pieces)
                if (p.Placed && !p.Fixed)
                    n++;
            return n;
        }

        /// <summary>
        /// O passo da mesa: se há peças a mais no lugar desde o último passo, o marco alcançado (HTML: is). Peças a menos
        /// (desfazer) só atualizam a conta.
        /// </summary>
        public TableMilestone Check()
        {
            Advanced = false;
            var done = Done(_table);
            if (done == _done) return TableMilestone.None;
            var more = done > _done;
            _done = done;
            if (!more || _table.Complete) return TableMilestone.None;
            Advanced = true;
            var free = 0;
            foreach (var p in _table.Pieces)
                if (!p.Fixed)
                    free++;
            var fraction = (double)done / System.Math.Max(1, free);
            if (!_border && _table.Pieces.Any(p => p.Shape.Border) &&
                _table.Pieces.Where(p => p.Shape.Border).All(p => p.Placed))
            {
                _border = true;
                return TableMilestone.Border;
            }
            // HTML: for [q75, .75], [q50, .5], [q25, .25]: o primeiro não marcado que a fração alcançou.
            if (!_threeQuarters && fraction >= .75)
            {
                _threeQuarters = _quarter = _half = true;
                return TableMilestone.ThreeQuarters;
            }
            if (!_half && fraction >= .5)
            {
                _half = _quarter = true;
                return TableMilestone.Half;
            }
            if (!_quarter && fraction >= .25)
            {
                _quarter = true;
                return TableMilestone.Quarter;
            }
            return TableMilestone.None;
        }
    }
}
