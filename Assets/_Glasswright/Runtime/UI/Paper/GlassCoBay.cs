using System.Collections.Generic;

namespace Glasswright.UI.Paper
{
    /// <summary>Um vão da prateleira, com as folhas de uma família (E02; HTML: .bay).</summary>
    public sealed class GlassCoBay
    {
        public GlassCoBay(string name, string note)
        {
            Name = name;
            Note = note;
        }

        public string Name { get; }

        /// <summary>"levar 0,2 m²" ou "no pedido"; null quando a encomenda não espera esta cor (sem laço nas folhas).</summary>
        public string Note { get; }

        public List<GlassCoSheet> Sheets { get; } = new List<GlassCoSheet>();
    }
}
