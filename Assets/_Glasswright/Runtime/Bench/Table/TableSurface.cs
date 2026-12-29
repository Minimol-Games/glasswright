using System.Collections.Generic;
using System.Linq;
using Glasswright.Bench.Rendering;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Cutting;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Bench;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D13 · o fundo da mesa (HTML: _desenharFundo) e o que fica deitado nele: a madeira do tampo, que acompanha a
    /// câmera, a luz do tampo (gwTampoLuz), os feltros sob as tiras de chumbo, o tabuleiro com a silhueta do vitral, as
    /// peças encaixadas (as camadas do desenhar: fio de luz, vidro, bloom, brilho e o chumbo do corte de estrutura) e,
    /// por cima, as peças soltas (_desenharPeca, com as tiras de chumbo soltas). Um quad que cobre a
    /// tela lógica inteira, desenhado pelo shader TableSurface, que faz a conta do canvas nos bytes sRGB (como o HTML
    /// mistura). As texturas do vitral saem do <see cref="WindowArtRenderer"/> e são refeitas só quando mudam (vitral,
    /// qualidade, luz, peças encaixadas; a camada das soltas, também com a câmera e as soltas). Depois da câmera
    /// (<see cref="TableCameraRig"/>) em cada quadro.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class TableSurface : MonoBehaviour
    {
        private static readonly int CamId = Shader.PropertyToID("_Cam");
        private static readonly int LightId = Shader.PropertyToID("_Light");
        private static readonly int SilMaskId = Shader.PropertyToID("_SilMask");
        private static readonly int SilHaloId = Shader.PropertyToID("_SilHalo");
        private static readonly int PlacedGlassId = Shader.PropertyToID("_PlacedGlass");
        private static readonly int PlacedGlowId = Shader.PropertyToID("_PlacedGlow");
        private static readonly int BloomId = Shader.PropertyToID("_Bloom");
        private static readonly int LooseId = Shader.PropertyToID("_Loose");
        private static readonly int LooseHeldId = Shader.PropertyToID("_LooseHeld");
        private static readonly int LooseMultiplyId = Shader.PropertyToID("_LooseMultiply");
        private static readonly int LooseScreenId = Shader.PropertyToID("_LooseScreen");
        private static readonly int MatsId = Shader.PropertyToID("_Mats");
        private static readonly int SilhouetteId = Shader.PropertyToID("_Silhouette");
        private static readonly int LayersId = Shader.PropertyToID("_Layers");
        private static readonly int SheenId = Shader.PropertyToID("_Sheen");
        private static readonly int Sheen2Id = Shader.PropertyToID("_Sheen2");
        private static readonly int PlacedLeadId = Shader.PropertyToID("_PlacedLead");
        private static readonly int LeadId = Shader.PropertyToID("_Lead");
        private static readonly int FeltsId = Shader.PropertyToID("_Felts");
        private static readonly int BoxId = Shader.PropertyToID("_Box");
        private static readonly int ShineId = Shader.PropertyToID("_Shine");
        private static readonly int ShineMaskId = Shader.PropertyToID("_ShineMask");
        private static readonly int BoxRectId = Shader.PropertyToID("_BoxRect");
        private static readonly int RingMaskId = Shader.PropertyToID("_RingMask");
        private static readonly int RingsId = Shader.PropertyToID("_Rings");
        private static readonly int V10LeadId = Shader.PropertyToID("_V10Lead");
        private static readonly int V10FrameId = Shader.PropertyToID("_V10Frame");
        private static readonly int V10Id = Shader.PropertyToID("_V10");
        private static readonly int CompleteId = Shader.PropertyToID("_Complete");
        private static readonly int CompleteRectId = Shader.PropertyToID("_CompleteRect");
        private static readonly int CompleteArtId = Shader.PropertyToID("_CompleteArt");
        private static readonly int CompleteBloomId = Shader.PropertyToID("_CompleteBloom");
        private static readonly int ReferenceId = Shader.PropertyToID("_Reference");
        private static readonly int TemplateMaskId = Shader.PropertyToID("_TemplateMask");
        private static readonly int[] FeltIds =
            { Shader.PropertyToID("_Felt0"), Shader.PropertyToID("_Felt1"), Shader.PropertyToID("_Felt2") };

        // HTML: desenhar, alfa do fio de luz (,9 no movimento reduzido, senão ,82 + ,18 · sen(1,7 t)).
        private const double GlowReduced = .9, GlowBase = .82, GlowSwing = .18, GlowSpeed = 1.7;
        private const double MaxQuality = 4; // HTML: R.tetoMesa ?? 4

        [SerializeField] private TableCameraRig _rig;
        [SerializeField] private Renderer _surface;
        [SerializeField] private WindowArtStyle _style;

        [Tooltip("D06 · a camada da solda, por cima da mesa.")]
        [SerializeField] private TableSolderLayer _solderLayer;

        [Tooltip("D07 · a camada do pó de giz do polimento, por cima da solda.")]
        [SerializeField] private TablePolishLayer _polishLayer;

        [Tooltip("Mesa de luz acesa (HTML: mesa.luz).")]
        [SerializeField] private bool _lit = true;

        [Tooltip("Quanto a luz da mesa já acendeu, de 0 a 1, em passos de 0,05 (HTML: luzMesa). Na bancada vem do Core " +
                 "a cada quadro (BenchTable.Light).")]
        [SerializeField, Range(0, 1)] private float _tableLight = 1;

        [Tooltip("Silhueta do vitral no tabuleiro (HTML: mesa.silhueta; escondida na mesa Desafio). Provisório até " +
                 "as opções (E11).")]
        [SerializeField] private bool _silhouetteVisible = true;

        private bool _highContrast, _lowPower;
        private MaterialPropertyBlock _props;
        private WindowArtRenderer _renderer;
        private readonly TableQuality _quality = new TableQuality();
        private readonly List<int> _placed = new List<int>();
        private readonly List<int> _v10Placed = new List<int>();
        private bool _v10Dirty;
        private readonly List<LoosePiece> _loose = new List<LoosePiece>();
        private readonly List<int> _placedLead = new List<int>();
        private readonly List<double4> _felts = new List<double4>();

        private StainedGlass _glass;
        private CutKind _cut;
        private IReadOnlyList<CutPiece> _pieces;
        private IReadOnlyList<double2> _centers;
        private IReadOnlyList<LeadPanel> _panels;
        private LeadStripArt _leadArt;
        private RenderTexture _leadLayer;
        private bool _leadDirty;
        private double _glassBoxOpen = 1;
        private double _networkShine = -1;
        private RenderTexture _shineMask;
        private RenderTexture _solderNetwork;
        private int _activeRing = -1;
        private RenderTexture _ringMask;
        private RenderTexture _guideRingMask; // D10 · o anel 1 aceso pela mão-guia (pathAneis[1])
        private RenderTexture _v10Lead, _v10Frame;
        private double _completeTime = -1;
        private RenderTexture _completeArt, _completeBloom;
        private bool _referenceOnBoard;
        private RenderTexture _templateMask, _referenceThumb;
        private double _referenceThumbK;
        private bool _referenceThumbLit;
        private RenderTexture _mask, _halo, _frontLit, _frontUnlit, _layerGlass, _layerGlow, _bloom, _looseLayer;

        // D04 · as peças na mão e a luz colorida delas (multiply e screen), compostas por cima das paradas.
        private RenderTexture _looseHeld, _looseMultiply, _looseScreen;
        private bool _heldLayers;
        private LoosePieceArt _looseArt;
        private RenderTexture _pileSheet, _pileLeadSheet; // D08 · cópias sRGB das folhas para a grade do monte
        private LoosePieceArt _pileSheetArt;
        private bool _artDirty, _layersDirty, _looseDirty;
        private bool _renderedLit;
        private double4 _looseView;

        /// <summary>D06 · a camada que desenha a solda por cima da mesa (pode faltar).</summary>
        public TableSolderLayer SolderLayer => _solderLayer;

        /// <summary>
        /// D08 · a camada dos tapetes de feltro, do tamanho do canvas, composta antes das peças soltas (HTML:
        /// _desenharTapetes); null sem tapetes.
        /// </summary>
        public Texture Mats { get; set; }

        /// <summary>D07 · a camada que desenha o pó de giz do polimento (pode faltar).</summary>
        public TablePolishLayer PolishLayer => _polishLayer;

        public bool Lit
        {
            get => _lit;
            set => _lit = value;
        }

        /// <summary>H · sem o bloom e as faixas de brilho do vidro, e o florescer a ,6 (HTML: R.baixoConsumo).</summary>
        public bool LowPower
        {
            get => _lowPower;
            set
            {
                if (_lowPower == value) return;
                _lowPower = value;
                _layersDirty = _looseDirty = true;
            }
        }

        /// <summary>H · contorno claro nas peças e a madeira mais clara (HTML: acesso.contraste_ui, p9 e refazerPecas).</summary>
        public bool HighContrast
        {
            get => _highContrast;
            set
            {
                if (_highContrast == value) return;
                _highContrast = value;
                _artDirty = true;
            }
        }

        public float TableLight
        {
            get => _tableLight;
            set => _tableLight = Mathf.Clamp01(value);
        }

        public bool SilhouetteVisible
        {
            get => _silhouetteVisible;
            set => _silhouetteVisible = value;
        }

        /// <summary>
        /// Qualidade fixa dos sprites (px por px da mesa), no lugar da escolhida pelo zoom (HTML: renderizar(q));
        /// null segue a câmera (HTML: qualidadeDesejada).
        /// </summary>
        public double? FixedQuality { get; set; }

        /// <summary>A qualidade em que as peças estão desenhadas (0 antes do primeiro desenho).</summary>
        public double Quality => _quality.Current;

        /// <summary>As peças encaixadas, na ordem em que encaixaram.</summary>
        public IReadOnlyList<int> Placed => _placed;

        /// <summary>As tiras de chumbo encaixadas, pelo índice do painel.</summary>
        public IReadOnlyList<int> PlacedLead => _placedLead;

        /// <summary>
        /// Quanto a caixa de vidros do corte de estrutura está aberta, 0–1 (HTML: caixaAberta): abaixo de 1 a mesa
        /// desenha o fundo da caixa e, sobre as soltas paradas, a tampa que some e sobe enquanto ela abre. 1 (o
        /// padrão) é a caixa fora da mesa.
        /// </summary>
        public double GlassBoxOpen
        {
            get => _glassBoxOpen;
            set
            {
                var open = math.saturate(value);
                if (open == _glassBoxOpen) return;
                _glassBoxOpen = open;
                _looseDirty = true;
            }
        }

        /// <summary>
        /// O brilho que corre a rede de chumbo do corte de estrutura depois que ela fecha, 0–1 (HTML: redeBrilho): de 0
        /// a 1 (sem o 1) a mesa soma o traço dourado por cima das camadas (_brilhoRede); −1 (o padrão) é sem brilho.
        /// </summary>
        public double NetworkShine
        {
            get => _networkShine;
            set => _networkShine = value;
        }

        /// <summary>
        /// O anel ativo do corte radial (HTML: anelAtivo; o número de anéis quando todos estão completos): a mesa
        /// contorna no fundo as peças dos outros anéis e pinta o ativo em dourado, pulsando, por cima das camadas. −1
        /// (o padrão, e fora do radial) é sem anéis.
        /// </summary>
        public int ActiveRing
        {
            get => _activeRing;
            set
            {
                if (_activeRing == value) return;
                _activeRing = value;
                Free(ref _ringMask);
                FreeCompletion();
            }
        }

        /// <summary>
        /// Segundos desde que a mesa ficou completa (HTML: tCompleto): o vitral inteiro aparece por cima das camadas e,
        /// com a mesa acesa, o florescer soma em screen (<see cref="TableCompletion"/>). −1 (o padrão) é a mesa
        /// incompleta.
        /// </summary>
        public double CompleteTime
        {
            get => _completeTime;
            set => _completeTime = value;
        }

        /// <summary>
        /// D08 · a referência está no tabuleiro (HTML: refModo "mesa"): o vitral inteiro a ,25 por cima da silhueta e, no
        /// chumbo e na estrutura, o contorno das peças de vidro (pathGabarito).
        /// </summary>
        public bool ReferenceOnBoard
        {
            get => _referenceOnBoard;
            set => _referenceOnBoard = value;
        }

        /// <summary>
        /// D08 · o desenho do vitral para o cartão da referência em escala <paramref name="k"/>, com a luz da mesa
        /// (HTML: C5, j1(t, Z·A, mesa.luz)); refeito quando a escala, a luz ou o vitral mudam. Null sem vitral.
        /// </summary>
        public Texture ReferenceThumbnail(double k)
        {
            if (_glass == null || _style == null) return null;
            if (_referenceThumb != null && _referenceThumbK == k && _referenceThumbLit == _lit) return _referenceThumb;
            Free(ref _referenceThumb);
            _renderer ??= new WindowArtRenderer(_style);
            _referenceThumb = _renderer.RenderReferenceThumb(_glass, k, _lit);
            _referenceThumbK = k;
            _referenceThumbLit = _lit;
            return _referenceThumb;
        }

        /// <summary>D02 · as folhas de vidro da mesa de corte de <paramref name="art"/>; quem chama as solta.</summary>
        public CuttingSheetTextures CuttingSheets(CuttingArt art)
        {
            if (_style == null) return null;
            _renderer ??= new WindowArtRenderer(_style);
            return new CuttingSheetTextures(_renderer, art);
        }

        /// <summary>
        /// D08 · o desenho da peça para a grade do monte aberto (HTML: z5, o cv da peça com a luz da mesa): o relevo
        /// das peças soltas, ou a tira de chumbo, numa cópia sRGB da folha. Sem textura enquanto a arte não existe.
        /// </summary>
        public PieceThumb PileThumb(TablePiece piece)
        {
            if (_glass == null || _pieces == null || _renderer == null || piece == null) return default;
            var s = PieceSpriteLayout.BoardScale(_glass);
            RenderTexture sheet;
            double4 r;
            Vector2 size;
            if (piece.IsLead)
            {
                if (_leadArt == null) return default;
                var i = piece.Shape.SourceIndex;
                r = _leadArt.Slot(i);
                var l = _leadArt.Layouts[i];
                size = new Vector2((float)(l.Width * s), (float)(l.Height * s));
                sheet = _leadArt.Texture;
                if (_pileLeadSheet == null) _pileLeadSheet = WindowArtRenderer.SrgbCopy(sheet, "PileLeadSheet");
                return Thumb(_pileLeadSheet, r, size, piece);
            }

            if (_looseArt == null)
            {
                if (_frontLit == null || _frontUnlit == null) return default;
                _looseArt = _renderer.RenderLooseArt(_frontLit, _frontUnlit, _glass, _pieces, _quality.Current, _lit);
                _looseDirty = true;
            }
            var k = piece.Shape.SourceIndex;
            r = WindowArtRenderer.ReliefRect(_looseArt, _glass, _pieces[k], k);
            var sprite = PieceSpriteLayout.For(_glass, _pieces[k], _looseArt.Quality);
            size = new Vector2((float)(sprite.Width * s), (float)(sprite.Height * s));
            if (_pileSheet == null || _pileSheetArt != _looseArt)
            {
                Free(ref _pileSheet);
                _pileSheet = WindowArtRenderer.SrgbCopy(_looseArt.Relief, "PileReliefSheet");
                _pileSheetArt = _looseArt;
            }
            return Thumb(_pileSheet, r, size, piece);
        }

        /// <summary>
        /// D10 · o desenho do fantasma da mão-guia (HTML: M7.desenhar, o cv.lit da peça): a arte acesa com os triângulos
        /// da peça de vidro, ou a tira de chumbo na folha. Sem textura enquanto a arte não existe.
        /// </summary>
        public GuideGhostArt GuideGhost(TablePiece piece)
        {
            if (_glass == null || _pieces == null || piece == null) return default;
            var i = piece.Shape.SourceIndex;
            if (piece.IsLead)
                return _leadArt == null
                    ? default
                    : new GuideGhostArt(_leadArt.Texture, true, null, _leadArt.Centers[i], 1, _leadArt.Slot(i),
                        _leadArt.Layouts[i]);
            return _looseArt == null
                ? default
                : new GuideGhostArt(_looseArt.FrontLit, false, _looseArt.Meshes[i], _centers[i], _looseArt.K, default,
                    null);
        }

        /// <summary>
        /// D10 · a máscara do anel 1 do radial que a mão-guia acende (HTML: pathAneis[1]): a de
        /// <see cref="WindowArtRenderer.RenderRingMask"/> com o anel 1 ativo, cujo G é o preenchimento, na área das
        /// camadas (o tabuleiro com <see cref="WindowArtRenderer.LayerPad"/> de cada lado). Null fora do radial ou sem
        /// vitral.
        /// </summary>
        public Texture GuideRingMask()
        {
            if (_cut != CutKind.Radial || _glass == null || _pieces == null || _renderer == null) return null;
            if (_guideRingMask == null)
                _guideRingMask = _renderer.RenderRingMask(_glass, _pieces, 1, _quality.Current);
            return _guideRingMask;
        }

        private static PieceThumb Thumb(RenderTexture sheet, double4 r, Vector2 size, TablePiece piece)
        {
            float w = sheet.width, h = sheet.height;
            // A folha tem y para baixo (canvas); a UV do UI Toolkit, y para cima.
            var uv = new Rect((float)(r.x / w), (float)(1 - (r.y + r.w) / h), (float)(r.z / w), (float)(r.w / h));
            return new PieceThumb(sheet, uv, size, piece.Rotation, piece.Back);
        }

        /// <summary>Os feltros sob as tiras de chumbo: x, y, largura, altura em px da mesa (HTML: feltros).</summary>
        public IReadOnlyList<double4> Felts => _felts;

        /// <summary>As peças soltas, na ordem do desenho (de baixo para cima).</summary>
        public IReadOnlyList<LoosePiece> Loose => _loose;

        /// <summary>O vitral na mesa; null sem vitral.</summary>
        public StainedGlass Glass => _glass;

        /// <summary>
        /// Põe na mesa o vitral <paramref name="glass"/> cortado em <paramref name="pieces"/> (corte
        /// <paramref name="cut"/>), com as tiras de chumbo <paramref name="panels"/> no corte de estrutura, sem nenhuma
        /// peça encaixada nem solta e sem feltros (HTML: new C7).
        /// </summary>
        public void Show(StainedGlass glass, CutKind cut, IReadOnlyList<BenchPiece> pieces,
            IReadOnlyList<LeadPanel> panels = null)
        {
            ReleaseArt();
            _glass = glass;
            _cut = cut;
            _pieces = pieces.Select(p => p.Piece).ToList();
            _centers = pieces.Select(p => p.Traits.Center).ToList();
            _panels = panels != null && panels.Count > 0 ? panels : null;
            _placed.Clear();
            _v10Placed.Clear();
            _placedLead.Clear();
            _loose.Clear();
            _felts.Clear();
            _glassBoxOpen = 1;
            _networkShine = -1;
            _activeRing = -1;
            _completeTime = -1;
        }

        /// <summary>Encaixa a tira de chumbo <paramref name="index"/> (HTML: enc = true; entra na camada do chumbo).</summary>
        public void PlaceLead(int index)
        {
            if (_panels == null || index < 0 || index >= _panels.Count || _placedLead.Contains(index)) return;
            _placedLead.Add(index);
            _leadDirty = true;
            if (_loose.RemoveAll(p => p.IsLead && p.Index == index) > 0) _looseDirty = true;
        }

        /// <summary>Os feltros sob as tiras de chumbo, no máximo três (HTML: _feltroSob).</summary>
        public void SetFelts(IEnumerable<double4> felts)
        {
            _felts.Clear();
            _felts.AddRange(felts.Take(FeltIds.Length));
        }

        /// <summary>Se a mesa fecha o chumbo em volta das encaixadas (desenho da v10 no corte de chumbo).</summary>
        public bool V10Active => _glass != null && V10Lead.IsActive(_glass, _cut);

        /// <summary>
        /// D13 · as peças com o chumbo da v10 já fechado, no chumbo fixo (HTML: gw10_chumbo, fe); as que ainda fecham
        /// são desenhadas por fora.
        /// </summary>
        public void SetV10Lead(IEnumerable<int> placed)
        {
            var list = placed.Where(i => _pieces != null && i >= 0 && i < _pieces.Count).ToList();
            if (list.SequenceEqual(_v10Placed)) return;
            _v10Placed.Clear();
            _v10Placed.AddRange(list);
            _v10Dirty = true;
        }

        /// <summary>Encaixa a peça <paramref name="index"/> (HTML: enc = true; entra na camada do vidro e sai das soltas).</summary>
        public void Place(int index)
        {
            if (_pieces == null || index < 0 || index >= _pieces.Count || _placed.Contains(index)) return;
            _placed.Add(index);
            _layersDirty = true;
            if (_loose.RemoveAll(p => !p.IsLead && p.Index == index) > 0) _looseDirty = true;
        }

        /// <summary>
        /// As peças soltas na mesa, na ordem do desenho (HTML: as peças sem enc, ordenadas por z); as encaixadas ficam de
        /// fora.
        /// </summary>
        public void SetLoose(IEnumerable<LoosePiece> loose)
        {
            _loose.Clear();
            if (_pieces != null)
                _loose.AddRange(loose.Where(p => p.IsLead
                    ? _panels != null && p.Index >= 0 && p.Index < _panels.Count && !_placedLead.Contains(p.Index)
                    : p.Index >= 0 && p.Index < _pieces.Count && !_placed.Contains(p.Index)));
            _looseDirty = true;
        }

        private void LateUpdate() => Apply(Time.unscaledDeltaTime);

        private void OnDestroy() => Release();

        /// <summary>Solta as texturas e o renderizador (a mesa fica sem vitral).</summary>
        public void Release()
        {
            ReleaseArt();
            _renderer?.Dispose();
            _renderer = null;
            _glass = null;
            _pieces = null;
            _centers = null;
            _panels = null;
            _placed.Clear();
            _v10Placed.Clear();
            _placedLead.Clear();
            _loose.Clear();
            _felts.Clear();
            _glassBoxOpen = 1;
            _networkShine = -1;
        }

        /// <summary>
        /// Põe o quad sobre a tela lógica, refaz as texturas do vitral que mudaram e passa tudo ao shader.
        /// <paramref name="dt"/> conta a espera da qualidade nova (<see cref="TableQuality"/>).
        /// </summary>
        public void Apply(double dt = 0)
        {
            if (_rig == null || _surface == null) return;
            var cam = _rig.Model;
            double z = cam.Zoom, w = TableLayout.ScreenWidth, h = TableLayout.ScreenHeight;
            // A tela lógica no mundo da mesa (y para cima na Unity).
            var t = _surface.transform;
            t.position = new Vector3((float)((w / 2 - cam.X) / z), (float)(-(h / 2 - cam.Y) / z), 0);
            t.rotation = Quaternion.identity;
            t.localScale = new Vector3((float)(w / z), (float)(h / z), 1);

            _props ??= new MaterialPropertyBlock();
            _surface.GetPropertyBlock(_props);
            _props.SetVector(CamId, new Vector4((float)z, (float)cam.X, (float)cam.Y, (float)_rig.PixelRatio));
            // HTML: luzMesa arredondada a 0,05 (Math.round(luzMesa · 20) / 20).
            var light = Mathf.Floor(_tableLight * 20 + .5f) / 20;
            _props.SetVector(LightId, new Vector4(_lit ? 1 : 0, light, _highContrast ? 1 : 0, 0));
            _props.SetVector(FeltsId, new Vector4(_felts.Count, 0, 0, 0));
            var box = GlassBox.Rect;
            _props.SetVector(BoxId, new Vector4(_glassBoxOpen < 1 ? 1 : 0, 0, 0, 0));
            _props.SetVector(BoxRectId, new Vector4((float)box.x, (float)box.y, (float)box.z, (float)box.w));
            for (var i = 0; i < _felts.Count; i++)
                _props.SetVector(FeltIds[i], new Vector4((float)_felts[i].x, (float)_felts[i].y, (float)_felts[i].z,
                    (float)_felts[i].w));
            ApplyGlass(dt);
            _surface.SetPropertyBlock(_props);
        }

        private void ApplyGlass(double dt)
        {
            if (_glass == null || _pieces == null || _style == null)
            {
                _props.SetVector(SilhouetteId, Vector4.zero);
                _props.SetVector(LayersId, Vector4.zero);
                _props.SetVector(LeadId, Vector4.zero);
                _props.SetVector(ShineId, Vector4.zero);
                _props.SetVector(RingsId, Vector4.zero);
                _props.SetVector(CompleteId, Vector4.zero);
                _props.SetVector(ReferenceId, Vector4.zero);
                return;
            }
            var cam = _rig.Model;
            var desired = FixedQuality ?? TableCamera.Quality(cam.Zoom, cam.TargetZoom, _rig.PixelRatio, MaxQuality);
            if (_quality.Update(desired, dt)) _artDirty = true;
            if (_renderedLit != _lit) _layersDirty = _looseDirty = true;
            Render();

            _props.SetTexture(SilMaskId, _mask);
            _props.SetTexture(SilHaloId, _halo);
            var hasLoose = (_loose.Count > 0 || _glassBoxOpen < 1) && _looseLayer != null;
            if (hasLoose) _props.SetTexture(LooseId, _looseLayer);
            var held = hasLoose && _heldLayers;
            if (held)
            {
                _props.SetTexture(LooseHeldId, _looseHeld);
                _props.SetTexture(LooseMultiplyId, _looseMultiply);
                _props.SetTexture(LooseScreenId, _looseScreen);
            }
            var hasMats = Mats != null;
            if (hasMats) _props.SetTexture(MatsId, Mats);
            _props.SetVector(SilhouetteId,
                new Vector4(_silhouetteVisible ? 1 : 0, hasLoose ? 1 : 0, hasMats ? 1 : 0, held ? 1 : 0));
            var shine = _networkShine >= 0 && _networkShine < 1 && _shineMask != null;
            if (shine) _props.SetTexture(ShineMaskId, _shineMask);
            _props.SetVector(ShineId, new Vector4(shine ? 1 : 0, (float)_networkShine, 0, 0));
            var rings = _ringMask != null;
            if (rings) _props.SetTexture(RingMaskId, _ringMask);
            // HTML: desenhar, o pulso do anel ativo pelo mesmo relógio do fio de luz.
            var pulse = RadialRings.Pulse(Time.unscaledTimeAsDouble, _rig.ReducedMotion);
            _props.SetVector(RingsId, new Vector4(rings ? 1 : 0, (float)RadialRings.FillAlpha(pulse),
                (float)RadialRings.StrokeAlpha(pulse), (float)RadialRings.OutlineAlpha));
            SetCompletion();
            // HTML: gw10_chumbo, depois do vidro e antes do bloom, só nos desenhos da v10 no corte de chumbo.
            var v10Lead = _v10Lead != null;
            if (v10Lead) _props.SetTexture(V10LeadId, _v10Lead);
            if (_v10Frame != null) _props.SetTexture(V10FrameId, _v10Frame);
            _props.SetVector(V10Id, new Vector4(v10Lead ? 1 : 0, _v10Frame != null ? 1 : 0,
                (float)V10Lead.PieceHighlightAlpha, (float)V10Lead.FrameHighlightAlpha));
            var hasLead = _placedLead.Count > 0 && _leadLayer != null;
            if (hasLead) _props.SetTexture(PlacedLeadId, _leadLayer);
            _props.SetVector(LeadId, new Vector4(hasLead ? 1 : 0, 0, 0, 0));
            if (_placed.Count == 0)
            {
                _props.SetVector(LayersId, Vector4.zero);
                return;
            }
            _props.SetTexture(PlacedGlassId, _layerGlass);
            _props.SetTexture(PlacedGlowId, _layerGlow);
            if (_bloom != null) _props.SetTexture(BloomId, _bloom);
            var complete = _placed.Count == _pieces.Count;
            var glow = !_lit || complete ? 0
                : _rig.ReducedMotion ? GlowReduced
                : GlowBase + GlowSwing * math.sin(Time.unscaledTimeAsDouble * GlowSpeed);
            // O fator do vidro principal (FTQ_FATOR_VIDRO) fica em 1 até o catálogo trazer o vidro_principal.
            // D05 · o pulso do momento de janela (HTML: v._ftqPulso no gw103_janela).
            var bloom = _lit && !_lowPower ? BoardBloom.Alpha(_tableLight, null, TableWindowMoment.PulseAge(_completeTime)) : 0;
            _props.SetVector(LayersId, new Vector4(1, (float)glow, (float)bloom, _lit && !_lowPower ? 1 : 0));
            SetSheen(cam);
        }

        // HTML: desenhar com completo: o vitral inteiro em (ox, oy, W·s, H·s) com K2(tCompleto / ,6) e o florescer com a
        // margem em screen com min(,42, ,42·acesa), só com a mesa acesa.
        private void SetCompletion()
        {
            var art = TableCompletion.ArtAlpha(_completeTime, _rig.ReducedMotion);
            var bloom = _lit && _completeBloom != null ? TableCompletion.BloomAlpha(TableCompletion.Glow(_completeTime), _lowPower) : 0;
            var fit = TableBoardFit.For(_glass);
            if (_completeArt != null)
            {
                _props.SetTexture(CompleteArtId, _completeArt);
                _props.SetVector(CompleteRectId, new Vector4((float)fit.Origin.x, (float)fit.Origin.y,
                    (float)(_glass.Width * fit.Scale), (float)(_glass.Height * fit.Scale)));
            }
            // D08 · HTML: _desenharFundo com refModo "mesa": o vitral inteiro a ,25 e o pathGabarito.
            var reference = _referenceOnBoard && _completeArt != null;
            var template = reference && _templateMask != null;
            if (template) _props.SetTexture(TemplateMaskId, _templateMask);
            _props.SetVector(ReferenceId, new Vector4(reference ? (float)TableReference.BoardAlpha : 0,
                template ? (float)TableReference.TemplateColor.A : 0, 0, 0));
            if (_completeArt == null || art <= 0)
            {
                _props.SetVector(CompleteId, Vector4.zero);
                return;
            }
            if (bloom > 0) _props.SetTexture(CompleteBloomId, _completeBloom);
            _props.SetVector(CompleteId, new Vector4((float)art, (float)bloom, (float)TableCompletion.BloomPad, 0));
        }

        // HTML: gwBrilhoMesa; cada faixa vai como o deslocamento do centro dela na diagonal do tabuleiro.
        private void SetSheen(TableCamera cam)
        {
            var bands = SpecularBand.ForBoard(new SpecularBand.Camera(cam.Zoom, cam.X, cam.Y), TableLayout.Board);
            var board = TableLayout.Board;
            var center = board.xy + board.zw / 2;
            var offsets = new float[5];
            for (var i = 0; i < offsets.Length; i++) offsets[i] = 1e9f;
            var hw = 0.0;
            for (var i = 0; i < bands.Count && i < offsets.Length; i++)
            {
                hw = math.length(bands[i].End - bands[i].Start) / 2;
                offsets[i] = (float)(math.dot(bands[i].Start - center, new double2(1, 1)) * math.SQRT2_DBL / 2 + hw);
            }
            _props.SetVector(SheenId, new Vector4(offsets[0], offsets[1], offsets[2], offsets[3]));
            _props.SetVector(Sheen2Id, new Vector4(offsets[4], (float)math.max(hw, 1e-3), 0, 0));
        }

        private void Render()
        {
            _renderer ??= new WindowArtRenderer(_style);
            if (_mask == null)
            {
                _mask = _renderer.RenderSilhouetteMask(_glass, TableBoardQuality);
                _halo = _renderer.RenderSilhouetteHalo(_glass);
            }
            if (_artDirty)
            {
                // As duas artes: a da luz atual para as encaixadas, as duas para as soltas (sombra e espessura da
                // acesa, a mistura fora do tabuleiro).
                Free(ref _frontLit);
                Free(ref _frontUnlit);
                _frontLit = _renderer.RenderPieces(_glass, _cut, _pieces, _quality.Current, true, _highContrast);
                _frontUnlit = _renderer.RenderPieces(_glass, _cut, _pieces, _quality.Current, false, _highContrast);
                _artDirty = false;
                _layersDirty = true;
                FreeLooseArt();
                _leadArt?.Dispose();
                _leadArt = null;
                Free(ref _pileLeadSheet);
                Free(ref _shineMask);
                Free(ref _ringMask);
                Free(ref _guideRingMask);
                Free(ref _v10Frame);
                Free(ref _solderNetwork);
                Free(ref _templateMask);
            }
            if (_referenceOnBoard && TableReference.HasTemplate(_cut) && _templateMask == null)
                _templateMask = _renderer.RenderTemplateMask(_glass, _pieces, _quality.Current);
            var v10 = V10Lead.IsActive(_glass, _cut);
            if (v10 && _v10Frame == null)
            {
                _v10Frame = _renderer.RenderV10FrameMask(_glass, _quality.Current);
                _layersDirty = true;
            }
            if (_cut == CutKind.Radial && _activeRing >= 0 && _ringMask == null)
                _ringMask = _renderer.RenderRingMask(_glass, _pieces, _activeRing, _quality.Current);
            if (_panels != null && _networkShine >= 0 && _networkShine < 1 && _shineMask == null)
                _shineMask = _renderer.RenderNetworkShineMask(_glass, _panels, _quality.Current);
            // D06 · o canvas da rede acesa, feito quando a solda chega à luz (HTML: _canvasJuntas, guardado por q).
            var solder = _solderLayer != null ? _solderLayer.Solder : null;
            var networkLit = solder != null && (solder.State == SolderState.Light || solder.State == SolderState.End);
            if (networkLit && _solderNetwork == null)
                _solderNetwork = _renderer.RenderSolderNetwork(_glass, _quality.Current);
            if (_solderLayer != null) _solderLayer.SetNetwork(networkLit ? _solderNetwork : null, _quality.Current);
            if (_panels != null && _leadArt == null)
            {
                _leadArt = _renderer.RenderLeadArt(_glass, _panels, _quality.Current);
                _leadDirty = _looseDirty = true;
            }
            if (_leadDirty)
            {
                Free(ref _leadLayer);
                if (_placedLead.Count > 0) _leadLayer = _renderer.RenderPlacedLead(_leadArt, _glass, _placedLead);
                _leadDirty = false;
            }
            var lit = _lit;
            if (_v10Dirty || _layersDirty)
            {
                Free(ref _v10Lead);
                if (v10 && _v10Placed.Count > 0)
                    _v10Lead = _renderer.RenderV10LeadMask(_glass, _pieces, _v10Placed, _quality.Current);
                _v10Dirty = false;
            }
            if (_layersDirty)
            {
                Free(ref _layerGlass);
                Free(ref _layerGlow);
                Free(ref _bloom);
                if (_placed.Count > 0)
                {
                    _layerGlass = _renderer.RenderPlacedLayers(lit ? _frontLit : _frontUnlit, _glass, _pieces, _placed,
                        _quality.Current, out _layerGlow);
                    if (!_lowPower) _bloom = _renderer.RenderBloom(_layerGlass);
                }
                _layersDirty = false;
            }
            if (_renderedLit != lit)
            {
                FreeLooseArt();
                FreeCompletion();
            }
            if ((_completeTime >= 0 || _referenceOnBoard) && _completeArt == null)
            {
                // HTML: j1(v, d5(v, s·q), luz), o mesmo desenho da referência no tabuleiro (j1(v, s·q, luz)).
                var fit = TableBoardFit.For(_glass);
                _completeArt = _renderer.Render(_glass,
                    WindowArtRenderer.ClampScale(_glass, fit.Scale * _quality.Current), lit);
            }
            if (_completeTime >= 0 && lit && _completeBloom == null)
                _completeBloom = _renderer.RenderCompletionBloom(_glass, true);
            _renderedLit = lit;
            RenderLoose();
        }

        private long _looseDirtVersion;

        private void RenderLoose()
        {
            if (_loose.Count == 0 && _glassBoxOpen >= 1) return;
            if (_looseArt == null)
            {
                _looseArt = _renderer.RenderLooseArt(_frontLit, _frontUnlit, _glass, _pieces, _quality.Current, _lit);
                _looseDirty = true;
            }
            var cam = _rig.Model;
            var pxr = _rig.PixelRatio;
            int w = (int)math.round(TableLayout.ScreenWidth * pxr), h = (int)math.round(TableLayout.ScreenHeight * pxr);
            if (_looseLayer != null && (_looseLayer.width != w || _looseLayer.height != h))
            {
                Free(ref _looseLayer);
                FreeHeldLayers();
            }
            if (_looseLayer == null)
            {
                _looseLayer = NewLayer(w, h, "LoosePieces");
                _looseDirty = true;
            }
            // D04 · as camadas da mão só existem enquanto há peça na mão.
            var holding = false;
            foreach (var p in _loose) holding |= p.Held;
            if (holding && _looseHeld == null)
            {
                _looseHeld = NewLayer(w, h, "LooseHeld");
                _looseMultiply = NewLayer(w, h, "LooseMultiply");
                _looseScreen = NewLayer(w, h, "LooseScreen");
            }
            else if (!holding && _looseHeld != null) FreeHeldLayers();
            if (holding != _heldLayers) _looseDirty = true;
            _heldLayers = holding;
            var view = new double4(cam.Zoom, cam.X, cam.Y, pxr);
            // D03 · a sujeira muda a cada esfregada e a cada quadro em que seca: a camada é refeita quando alguma
            // máscara mudou de versão.
            var dirt = DirtVersion();
            if (dirt != _looseDirtVersion) _looseDirty = true;
            if (!_looseDirty && view.Equals(_looseView)) return;
            _renderer.RenderLooseLayer(_looseLayer, _looseArt, _glass, _pieces, _centers, _loose, cam.Zoom, cam.X,
                cam.Y, pxr, _leadArt, _glassBoxOpen, _looseHeld, _looseMultiply, _looseScreen, !_lowPower);
            _looseView = view;
            _looseDirty = false;
            _looseDirtVersion = dirt;
        }

        private static RenderTexture NewLayer(int w, int h, string name)
        {
            var t = new RenderTexture(w, h, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            t.Create();
            return t;
        }

        private void FreeHeldLayers()
        {
            Free(ref _looseHeld);
            Free(ref _looseMultiply);
            Free(ref _looseScreen);
        }

        private long DirtVersion()
        {
            long v = 0;
            foreach (var p in _loose)
                if (p.Dirt != null) v = v * 31 + p.Dirt.Version + 1;
            return v;
        }

        /// <summary>Px da mesa por px do canvas do tabuleiro (as texturas Board_* têm q = 2).</summary>
        private const double TableBoardQuality = 2;

        private void FreeCompletion()
        {
            Free(ref _completeArt);
            Free(ref _completeBloom);
        }

        private void FreeLooseArt()
        {
            _looseArt?.Dispose();
            _looseArt = null;
            Free(ref _pileSheet);
            _pileSheetArt = null;
            _looseDirty = true;
        }

        private void ReleaseArt()
        {
            Free(ref _mask);
            Free(ref _halo);
            Free(ref _frontLit);
            Free(ref _frontUnlit);
            Free(ref _layerGlass);
            Free(ref _layerGlow);
            Free(ref _bloom);
            Free(ref _looseLayer);
            FreeHeldLayers();
            Free(ref _leadLayer);
            Free(ref _shineMask);
            Free(ref _solderNetwork);
            if (_solderLayer != null) _solderLayer.SetNetwork(null, 1);
            Free(ref _ringMask);
            Free(ref _guideRingMask);
            Free(ref _v10Lead);
            Free(ref _v10Frame);
            Free(ref _templateMask);
            Free(ref _referenceThumb);
            FreeCompletion();
            _leadArt?.Dispose();
            _leadArt = null;
            Free(ref _pileLeadSheet);
            FreeLooseArt();
            _artDirty = true;
            _layersDirty = true;
        }

        private static void Free(ref RenderTexture rt)
        {
            if (rt == null) return;
            rt.Release();
            if (Application.isPlaying) Destroy(rt);
            else DestroyImmediate(rt);
            rt = null;
        }
    }
}
