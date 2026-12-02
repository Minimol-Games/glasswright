using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Cuts
{
    /// <summary>
    /// D12 · figuras das peças figurativas do clássico: a forma de cada figura, normalizada em [−1, 1] e já com as
    /// curvas calculadas (HTML: ftq_figPts), e as figuras de cada vitral, na ordem de escolha (HTML: FTQ_FIG_VITRAL).
    /// Os dados vêm de Data/Html/common/figures.json (Tools/extract/extract-data.mjs).
    /// </summary>
    public sealed class FigureSet
    {
        /// <summary>Figuras de um vitral sem lista própria. HTML: ftq_figurasAplicar.</summary>
        private static readonly string[] DefaultFigures = { "estrela", "folha", "coracao" };

        private readonly IReadOnlyDictionary<string, double2[]> _shapes;
        private readonly IReadOnlyDictionary<string, string[]> _byWindow;

        public FigureSet(IReadOnlyDictionary<string, double2[]> shapes, IReadOnlyDictionary<string, string[]> byWindow)
        {
            _shapes = shapes;
            _byWindow = byWindow;
        }

        /// <summary>Forma normalizada da figura, ou null se ela não existe.</summary>
        public double2[] Shape(string name) => _shapes.TryGetValue(name, out var s) ? s : null;

        /// <summary>Figuras que o vitral usa, na ordem em que são colocadas.</summary>
        public IReadOnlyList<string> ForWindow(string windowId) =>
            _byWindow.TryGetValue(windowId, out var list) ? list : DefaultFigures;
    }
}
