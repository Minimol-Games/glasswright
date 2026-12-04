using System.Linq;
using Glasswright.Core.Bench.Cuts;
using UnityEngine;

namespace Glasswright.Framework.Content
{
    /// <summary>
    /// D04 · as figuras das peças figurativas do clássico (HTML: ftq_figPts e FTQ_FIG_VITRAL), gerado do
    /// Data/Html/common/figures.json pelo importador do Editor (menu Glasswright ▸ Data ▸ Import Figures). Não editar à
    /// mão: mudar o extrator e importar de novo.
    /// </summary>
    [CreateAssetMenu(menuName = "Glasswright/Figure Catalog", fileName = "FigureCatalog")]
    public sealed class FigureCatalog : ScriptableObject
    {
        [SerializeField] private FigureShapeData[] _shapes = new FigureShapeData[0];
        [SerializeField] private WindowFiguresData[] _windows = new WindowFiguresData[0];

        private FigureSet _set;

        /// <summary>As figuras convertidas para o Core uma vez, para o <see cref="CutGenerator"/>.</summary>
        public FigureSet Set => _set ??= new FigureSet(
            _shapes.ToDictionary(s => s.Name, s => s.Points),
            _windows.ToDictionary(w => w.WindowId, w => w.Figures));

        /// <summary>Troca o conteúdo (só o importador do Editor chama).</summary>
        public void Replace(FigureShapeData[] shapes, WindowFiguresData[] windows)
        {
            _shapes = shapes;
            _windows = windows;
            _set = null;
        }
    }
}
