using System.Collections.Generic;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Content;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D13 · põe um vitral na mesa da cena de teste (Sandbox_Bench) com parte das peças encaixadas e as outras soltas
    /// em colunas à direita do tabuleiro, algumas giradas e viradas, para ver a silhueta, as camadas das peças e as
    /// soltas (<see cref="TableSurface"/>). O espalhamento de verdade é do D04. O corte é o clássico, sem as peças
    /// figurativas (o jogo ainda não tem as figuras importadas). Refaz quando um campo muda no Inspector durante o Play.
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

        [Tooltip("Vira uma peça solta a cada N (0 = nenhuma).")]
        [SerializeField, Min(0)] private int _flipEvery = 4;

        [Tooltip("Onde começam as colunas das soltas e o passo entre elas, em px da mesa.")]
        [SerializeField] private Vector2 _looseOrigin = new Vector2(1440, 190);

        [SerializeField] private float _looseStep = 120;

        [SerializeField, Min(1)] private int _looseRows = 7;

        private bool _dirty;

        private void Start() => Show();

        private void OnValidate() => _dirty = true;

        private void Update()
        {
            if (!_dirty) return;
            _dirty = false;
            Show();
        }

        /// <summary>
        /// Corta o vitral escolhido, põe na mesa, encaixa uma peça a cada <c>_placeEvery</c> e deixa as outras soltas
        /// em colunas.
        /// </summary>
        public void Show()
        {
            if (_surface == null || _catalog == null) return;
            var glass = _catalog.Get(_windowId);
            if (glass == null) return;
            var cut = CutGenerator.Generate(glass, CutKind.Classic, _size);
            _surface.Show(glass, CutKind.Classic, cut.Pieces);
            var loose = new List<LoosePiece>();
            for (var i = 0; i < cut.Pieces.Count; i++)
            {
                if (i % _placeEvery == 0)
                {
                    _surface.Place(i);
                    continue;
                }
                var n = loose.Count;
                var pos = new double2(_looseOrigin.x + n / _looseRows * _looseStep,
                    _looseOrigin.y + n % _looseRows * _looseStep);
                var back = _flipEvery > 0 && n % _flipEvery == _flipEvery - 1;
                loose.Add(new LoosePiece(i, pos, n % 4 * math.PI / 2, back));
            }
            _surface.SetLoose(loose);
        }
    }
}
