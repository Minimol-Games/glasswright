using System.Collections.Generic;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// Guarda os últimos cortes gerados, para reabrir uma mesa (ou trocar de prancha) sem cortar de novo. Pedir um
    /// corte guardado devolve a mesma instância e o põe como o mais recente; acima de 10, sai o mais antigo.
    /// HTML: bancada E4 (o Map usado pelo B6). Quem cria e guarda o cache é o dono da bancada, não um estático.
    /// </summary>
    public sealed class CutCache
    {
        /// <summary>Quantos cortes ficam guardados. HTML: B6, E4.size &gt; 10.</summary>
        public const int Capacity = 10;

        private readonly LinkedList<(string Key, BenchCut Cut)> _order = new LinkedList<(string, BenchCut)>();
        private readonly Dictionary<string, LinkedListNode<(string Key, BenchCut Cut)>> _byKey =
            new Dictionary<string, LinkedListNode<(string, BenchCut)>>();

        public int Count => _byKey.Count;

        /// <summary>O corte do vitral, guardado ou gerado agora. HTML: B6.</summary>
        public BenchCut Get(StainedGlass glass, CutKind kind, int size, FigureSet figures = null)
        {
            var key = Key(glass, kind, size, figures);
            if (_byKey.TryGetValue(key, out var node))
            {
                _order.Remove(node);
                _order.AddLast(node);
                return node.Value.Cut;
            }
            var cut = CutGenerator.Generate(glass, kind, size, figures);
            _byKey[key] = _order.AddLast((key, cut));
            if (_byKey.Count > Capacity)
            {
                _byKey.Remove(_order.First.Value.Key);
                _order.RemoveFirst();
            }
            return cut;
        }

        /// <summary>"vitral|corte|tamanho", com "|fig" no clássico com figuras. HTML: B6, t.</summary>
        private static string Key(StainedGlass glass, CutKind kind, int size, FigureSet figures) =>
            $"{glass.Id}|{kind.HtmlId()}|{size}" + (kind == CutKind.Classic && figures != null ? "|fig" : "");
    }
}
