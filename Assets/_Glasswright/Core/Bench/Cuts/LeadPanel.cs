using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// Um painel de chumbo do corte de estrutura: as linhas de chumbo que caem num retângulo da grade, como
    /// polilinhas arredondadas a 0,1 px (HTML: chumbos[i].linhas).
    /// </summary>
    public sealed class LeadPanel
    {
        public LeadPanel(IReadOnlyList<double2[]> lines)
        {
            Lines = lines;
        }

        public IReadOnlyList<double2[]> Lines { get; }
    }
}
