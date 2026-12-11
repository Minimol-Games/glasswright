using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D06 · o chip que sobe da junta com a nota ou o aviso e some em 1,9 s (HTML: chips, o {x, y, txt, q, t} do
    /// _gwChip).
    /// </summary>
    public readonly struct SolderChip
    {
        public SolderChip(double2 position, SolderChipText text, double age)
        {
            Position = position;
            Text = text;
            Age = age;
        }

        /// <summary>Onde o chip nasceu, em px da mesa; ele sobe 22 px e mais 10 no primeiro ,5 s.</summary>
        public double2 Position { get; }

        public SolderChipText Text { get; }

        /// <summary>Segundos desde o aviso (HTML: t).</summary>
        public double Age { get; }

        internal SolderChip Older(double dt) => new SolderChip(Position, Text, Age + dt);
    }
}
