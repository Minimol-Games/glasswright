using System.Linq;
using Glasswright.Core.Bench;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Content;
using UnityEngine;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D04 · abre um vitral na mesa da cena de teste (Sandbox_Bench) com a <see cref="BenchTable"/>: as peças
    /// espalhadas como no HTML, que o mouse pega, arrasta, gira, vira e encaixa (<see cref="TablePieceInput"/>), e a
    /// <see cref="TableSurface"/> desenha o estado da mesa a cada mudança. O corte é escolhido no Inspector
    /// (clássico, com as peças figurativas do <see cref="FigureCatalog"/> quando a opção está ligada, radial ou
    /// chumbo); o de estrutura fica de fora até a mesa desenhar as tiras de chumbo (D13). Refaz quando um campo muda no Inspector durante o Play.
    /// </summary>
    public sealed class TablePiecesPreview : MonoBehaviour
    {
        [SerializeField] private TableSurface _surface;
        [SerializeField] private TableCameraRig _rig;
        [SerializeField] private TablePieceInput _input;
        [SerializeField] private StainedGlassCatalog _catalog;
        [SerializeField] private FigureCatalog _figures;

        [Tooltip("Id do vitral no HTML: V01–V10, B01, B02.")]
        [SerializeField] private string _windowId = "V04";

        [Tooltip("Corte (HTML: corte). O de estrutura ainda não abre: as tiras de chumbo não são desenhadas (D13).")]
        [SerializeField] private CutKind _cut = CutKind.Classic;

        [Tooltip("Número de peças pedido; a mesa usa o tamanho do corte mais perto (HTML: tamanho, t5).")]
        [SerializeField] private int _size = 48;

        [Tooltip("Semente da mesa (HTML: sementeMesa).")]
        [SerializeField, Min(0)] private int _seed = 11;

        [Tooltip("Peças giradas ao abrir e girar com o botão direito, R e a roda (HTML: mesa.rotacao).")]
        [SerializeField] private bool _rotation = true;

        [Tooltip("Peças viradas ao abrir e virar com o clique duplo (HTML: mesa.viradas).")]
        [SerializeField] private bool _flips = true;

        [Tooltip("Blocos fora da moldura: vizinhas soltas na posição certa grudam e andam juntas (HTML: mesa.blocos).")]
        [SerializeField] private bool _clusters;

        [Tooltip("Peças figurativas: algumas peças do clássico têm a forma de uma figura (HTML: mesa.figuras).")]
        [SerializeField] private bool _figuresOn = true;

        [Tooltip("Folga do encaixe (HTML: mesa.encaixe).")]
        [SerializeField] private SnapTolerance _snap = SnapTolerance.Normal;

        [Tooltip("Restauro parcial: uma peça a cada N já vem no lugar (0 = nenhuma).")]
        [SerializeField, Min(0)] private int _fixedEvery;

        private BenchTable _table;
        private bool _dirty;

        /// <summary>A mesa aberta, ou null.</summary>
        public BenchTable Table => _table;

        /// <summary>O corte da mesa; trocar abre a mesa de novo.</summary>
        public CutKind Cut
        {
            get => _cut;
            set
            {
                _cut = value;
                Show();
            }
        }

        private void Start() => Show();

        private void OnEnable()
        {
            if (_input != null) _input.Changed += Sync;
        }

        private void OnDisable()
        {
            if (_input != null) _input.Changed -= Sync;
        }

        private void OnValidate() => _dirty = true;

        private void Update()
        {
            if (!_dirty) return;
            _dirty = false;
            Show();
        }

        /// <summary>Corta o vitral escolhido, abre a mesa (HTML: new C7) e põe as peças na superfície.</summary>
        public void Show()
        {
            if (_surface == null || _catalog == null) return;
            var glass = _catalog.Get(_windowId);
            if (glass == null) return;
            if (_cut == CutKind.Structure)
            {
                Debug.LogWarning("A prévia da mesa ainda não abre o corte de estrutura (as tiras de chumbo são do D13).",
                    this);
                return;
            }
            // HTML: t5(corte, tamanho, escala); o chumbo não tem tabela, cada célula é uma peça.
            var size = BenchSizeRules.TableSize(_cut.HtmlId(), _size, false) ?? _size;
            var cut = CutGenerator.Generate(glass, _cut, size,
                _figuresOn && _figures != null ? _figures.Set : null);
            var fixedPieces = _fixedEvery > 0
                ? Enumerable.Range(0, cut.Pieces.Count).Where(i => i % _fixedEvery == 0).ToList()
                : null;
            _table = new BenchTable(glass, cut, new TableSetup
            {
                Seed = (uint)_seed, Rotation = _rotation, Flips = _flips, Snap = _snap, Clusters = _clusters,
                ReducedMotion = true,
            }, fixedPieces);
            if (_rig != null) _rig.SetHome(_table.HomeZoom, _table.BigTableZoom);
            _surface.Show(glass, _cut, cut.Pieces);
            if (_input != null) _input.Init(_table);
            Sync();
        }

        /// <summary>
        /// Leva o estado da mesa à superfície: as encaixadas na camada do vidro e as soltas por ordem de empilhar
        /// (HTML: desenhar, peças sem enc ordenadas por z). As tiras de chumbo ainda não são desenhadas (D13).
        /// </summary>
        private void Sync()
        {
            if (_table == null || _surface == null) return;
            foreach (var p in _table.Pieces)
                if (p.Placed && !p.IsLead)
                    _surface.Place(p.Shape.SourceIndex);
            _surface.SetLoose(_table.Pieces.Where(p => !p.Placed && !p.IsLead).OrderBy(p => p.Z)
                .Select(p => new LoosePiece(p.Shape.SourceIndex, p.Position, p.Angle, p.Back)));
        }
    }
}
