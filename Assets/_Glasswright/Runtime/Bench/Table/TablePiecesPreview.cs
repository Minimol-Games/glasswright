using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Framework.Content;
using UnityEngine;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D13 · põe um vitral na mesa da cena de teste (Sandbox_Bench) com parte das peças encaixadas, para ver a
    /// silhueta e as camadas das peças (<see cref="TableSurface"/>). O corte é o clássico, sem as peças figurativas
    /// (o jogo ainda não tem as figuras importadas). Refaz quando um campo muda no Inspector durante o Play.
    /// </summary>
    public sealed class TablePiecesPreview : MonoBehaviour
    {
        [SerializeField] private TableSurface _surface;
        [SerializeField] private StainedGlassCatalog _catalog;

        [Tooltip("Id do vitral no HTML: V01–V10, B01, B02.")]
        [SerializeField] private string _windowId = "V04";

        [Tooltip("Número de peças do corte clássico (HTML: tamanho).")]
        [SerializeField] private int _size = 48;

        [Tooltip("Encaixa uma peça a cada N (1 = todas).")]
        [SerializeField, Min(1)] private int _placeEvery = 2;

        private bool _dirty;

        private void Start() => Show();

        private void OnValidate() => _dirty = true;

        private void Update()
        {
            if (!_dirty) return;
            _dirty = false;
            Show();
        }

        /// <summary>Corta o vitral escolhido, põe na mesa e encaixa uma peça a cada <c>_placeEvery</c>.</summary>
        public void Show()
        {
            if (_surface == null || _catalog == null) return;
            var glass = _catalog.Get(_windowId);
            if (glass == null) return;
            var cut = CutGenerator.Generate(glass, CutKind.Classic, _size);
            _surface.Show(glass, CutKind.Classic, cut.Pieces.Select(p => p.Piece).ToList());
            for (var i = 0; i < cut.Pieces.Count; i += _placeEvery) _surface.Place(i);
        }
    }
}
