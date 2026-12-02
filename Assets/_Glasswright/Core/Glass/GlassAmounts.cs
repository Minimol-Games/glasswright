using System.Collections.Generic;

namespace Glasswright.Core.Glass
{
    /// <summary>
    /// Quantidades por família de vidro (m² ou fração), na ordem de inserção. A ordem importa:
    /// é a ordem do objeto JS do HTML e aparece na tela (carta, pasta, pedido). CONVENCOES §5.
    /// </summary>
    public sealed class GlassAmounts
    {
        private readonly List<string> _families = new List<string>();
        private readonly Dictionary<string, double> _values = new Dictionary<string, double>();

        /// <summary>Famílias na ordem em que entraram.</summary>
        public IReadOnlyList<string> Families => _families;

        public int Count => _families.Count;

        public bool Contains(string family) => _values.ContainsKey(family);

        public double Get(string family) => _values.TryGetValue(family, out var v) ? v : 0;

        /// <summary>Define o valor; uma família nova vai para o fim, como num objeto JS.</summary>
        public GlassAmounts Set(string family, double value)
        {
            if (!_values.ContainsKey(family)) _families.Add(family);
            _values[family] = value;
            return this;
        }
    }
}
