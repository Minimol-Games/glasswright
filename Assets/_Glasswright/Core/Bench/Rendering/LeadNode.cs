using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// Um vértice da rede de chumbo do desenho, com os vértices próximos já fundidos (HTML: um nó do v0).
    /// </summary>
    public sealed class LeadNode
    {
        internal LeadNode(double2 position)
        {
            Position = position;
        }

        /// <summary>Posição em px do desenho: a do primeiro vértice que caiu aqui.</summary>
        public double2 Position { get; }

        /// <summary>Índices das regiões que passam por este vértice (HTML: regs).</summary>
        public SortedSet<int> Regions { get; } = new SortedSet<int>();

        /// <summary>Índices dos nós vizinhos pela borda de alguma região (HTML: viz).</summary>
        public SortedSet<int> Neighbors { get; } = new SortedSet<int>();

        /// <summary>
        /// Leva nó de solda: três ou mais regiões se encontram, ou duas na borda da silhueta (HTML: juncao).
        /// </summary>
        public bool IsJoint { get; internal set; }
    }
}
