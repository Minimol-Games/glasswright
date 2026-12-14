using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D10 · os textos que flutuam na mesa no montar (HTML: ftx_flutua pela ftxA_marco e pela ftxA_isso): os marcos
    /// "Borda completa" e "Metade" acima do meio do topo do tabuleiro, e o "Isso." sobre a peça que fecha o objetivo.
    /// </summary>
    public sealed class TableMarks
    {
        /// <summary>O "Isso." fica 1,6 s (HTML: ftx_flutua, dur 1600).</summary>
        public const double NiceTime = 1.6;

        private readonly List<TableMark> _marks = new List<TableMark>();

        /// <summary>Os textos na mesa, na ordem em que entraram, inclusive os que esperam o atraso.</summary>
        public IReadOnlyList<TableMark> Marks => _marks;

        /// <summary>O meio do topo do tabuleiro (HTML: J.x + J.w / 2, J.y).</summary>
        public static double2 BoardTop =>
            new double2(TableLayout.Board.x + TableLayout.Board.z / 2, TableLayout.Board.y);

        /// <summary>O texto do marco, se ele escreve (HTML: is; a borda e a metade).</summary>
        public void Milestone(TableMilestone milestone)
        {
            if (milestone == TableMilestone.Border)
                _marks.Add(new TableMark(TableMarkText.Border, BoardTop, TableMilestones.BorderDelay,
                    TableMilestones.BorderTime));
            else if (milestone == TableMilestone.Half)
                _marks.Add(new TableMark(TableMarkText.Half, BoardTop, 0, TableMilestones.HalfTime));
        }

        /// <summary>O "Isso." na peça (HTML: ftxA_isso, no ponto da última peça que encaixou).</summary>
        public void Nice(double2 piece) => _marks.Add(new TableMark(TableMarkText.Nice, piece, 0, NiceTime));

        /// <summary>O tempo passa; os que terminaram saem.</summary>
        public void Advance(double dt)
        {
            for (var i = _marks.Count - 1; i >= 0; i--)
            {
                _marks[i].Age += dt;
                if (_marks[i].Over) _marks.RemoveAt(i);
            }
        }

        /// <summary>A mesa fechou ou abriu de novo.</summary>
        public void Clear() => _marks.Clear();
    }
}
