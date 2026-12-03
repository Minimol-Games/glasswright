using System.Collections.Generic;
using Glasswright.Core.Bench.Cuts;
using UnityEngine;

namespace Glasswright.Framework.Content
{
    /// <summary>
    /// Os desenhos de vitral do jogo (HTML: bancada Z2), gerado do Data/Html/common/windows.json pelo importador do
    /// Editor (menu Glasswright ▸ Data ▸ Import Stained Glass). Não editar à mão: mudar o extrator e importar de novo.
    /// </summary>
    [CreateAssetMenu(menuName = "Glasswright/Stained Glass Catalog", fileName = "StainedGlassCatalog")]
    public sealed class StainedGlassCatalog : ScriptableObject
    {
        [SerializeField] private StainedGlassData[] _windows = new StainedGlassData[0];

        private Dictionary<string, StainedGlass> _cache;

        public IReadOnlyList<StainedGlassData> Windows => _windows;

        /// <summary>O desenho pelo id do HTML, convertido para o Core uma vez.</summary>
        public StainedGlass Get(string id)
        {
            _cache ??= new Dictionary<string, StainedGlass>();
            if (_cache.TryGetValue(id, out var glass)) return glass;
            foreach (var w in _windows)
                if (w.Id == id)
                    return _cache[id] = w.ToStainedGlass();
            throw new KeyNotFoundException($"Vitral {id} não está no catálogo.");
        }

        /// <summary>Troca o conteúdo (só o importador do Editor chama).</summary>
        public void Replace(StainedGlassData[] windows)
        {
            _windows = windows;
            _cache = null;
        }
    }
}
