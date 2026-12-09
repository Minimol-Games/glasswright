using System.Collections.Generic;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>D06 · as juntas de uma solda: as chaves, o resto e o raio da gota (HTML: _gwInit, _gw e _gwR).</summary>
    public sealed class SolderPlan
    {
        public SolderPlan(IReadOnlyList<SolderJoint> keys, IReadOnlyList<SolderJoint> rest, double radius)
        {
            Keys = keys;
            Rest = rest;
            Radius = radius;
        }

        /// <summary>As juntas que o ferro fecha, na ordem em que foram escolhidas (HTML: chaves).</summary>
        public IReadOnlyList<SolderJoint> Keys { get; }

        /// <summary>As outras juntas, da mais perto do centro do tabuleiro à mais longe (HTML: resto).</summary>
        public IReadOnlyList<SolderJoint> Rest { get; }

        /// <summary>Raio da gota, em px da mesa (HTML: _gwR).</summary>
        public double Radius { get; }
    }
}
