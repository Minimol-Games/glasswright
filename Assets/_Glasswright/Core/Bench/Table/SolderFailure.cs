using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D06 · a gota que falhou e cai da junta por ,4 s: fria (pouca solda) ou gorda (escorreu) (HTML: falhas, q "frio"
    /// ou "gordo").
    /// </summary>
    public readonly struct SolderFailure
    {
        public SolderFailure(double2 position, double age, bool runny)
        {
            Position = position;
            Age = age;
            Runny = runny;
        }

        /// <summary>A junta de onde a gota cai, em px da mesa.</summary>
        public double2 Position { get; }

        /// <summary>Segundos desde a falha (HTML: t).</summary>
        public double Age { get; }

        /// <summary>Escorreu: a gota gorda; senão, a fria da pouca solda.</summary>
        public bool Runny { get; }

        internal SolderFailure Older(double dt) => new SolderFailure(Position, Age + dt, Runny);
    }
}
