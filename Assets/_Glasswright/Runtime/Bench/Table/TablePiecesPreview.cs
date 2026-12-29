using System.Collections.Generic;
using System.Linq;
using Glasswright.Bench.Rendering;
using Glasswright.Core.Bench;
using Glasswright.Core.Bench.Cutting;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Bench.Tools;
using Glasswright.Core.State;
using Glasswright.Framework.Bench;
using Glasswright.Framework.Content;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D04 · abre um vitral na mesa da cena de teste (Sandbox_Bench) com a <see cref="BenchTable"/>: as peças
    /// espalhadas como no HTML, que o mouse pega, arrasta, gira, vira e encaixa (<see cref="TablePieceInput"/>), e a
    /// <see cref="TableSurface"/> desenha o estado da mesa a cada mudança. O corte é escolhido no Inspector
    /// (clássico, com as peças figurativas do <see cref="FigureCatalog"/> quando a opção está ligada, radial ou
    /// chumbo ou estrutura: as tiras de chumbo primeiro, nos feltros, e o vidro na caixa, que abre depois que a rede
    /// fecha).
    /// D06 · a mesa completa passa a soldar depois do momento de janela (<see cref="TableSolder.Due"/>), com o
    /// ferro no input (<see cref="TablePieceInput.SetSolder"/>) e o desenho na camada da solda da superfície
    /// (<see cref="TableSolderLayer"/>).
    /// D07 · no fim da solda (<see cref="TableSolder.Ended"/>, HTML: aoFim) vem o polimento, se a opção não pula:
    /// o pó de giz com os pontos da solda, o pano no input (<see cref="TablePieceInput.SetPolish"/>) e o desenho na
    /// camada do pó (<see cref="TablePolishLayer"/>); depois dele a mesa seguiria para o cs, que ainda não entrou.
    /// D02 · nos desenhos da v10 no corte de chumbo, a mesa de corte abre por cima da bancada na primeira vez
    /// (<see cref="BenchCutting.Start"/>), com a entrada da bancada desligada até ela sumir; no fim, as folhas
    /// escolhidas pintam o vitral (<see cref="SheetOptions.Apply"/>) e as peças vão aos montes por cor nas laterais
    /// (<see cref="BenchTable.LayoutCutPiles"/>). A encomenda da cena de teste é um <see cref="BenchOrderRecord"/> na
    /// memória (<see cref="Record"/>).
    /// D10 · ao entrar no montar, com a opção ligada e o corte ainda sem a mão-guia vista, nasce a mão-guia
    /// (<see cref="TableGuideHand"/>, HTML: j7): conta o tempo parado, zera com o ponteiro, some ao pegar uma peça (e o
    /// corte fica visto nesta cena) e com a mesa completa; o desenho vai na camada da mão-guia
    /// (<see cref="TableGuideHandLayer"/>).
    /// Refaz quando um campo muda no Inspector durante o Play.
    /// </summary>
    public sealed class TablePiecesPreview : MonoBehaviour
    {
        [SerializeField] private TableSurface _surface;
        [SerializeField] private TableCameraRig _rig;
        [SerializeField] private TablePieceInput _input;
        [SerializeField] private StainedGlassCatalog _catalog;
        [SerializeField] private FigureCatalog _figures;

        [Tooltip("Abre a mesa do Inspector ao começar (a cena de teste); a bancada do jogo espera o OpenOrder.")]
        [SerializeField] private bool _showOnStart = true;

        [Tooltip("Id do vitral no HTML: V01–V10, B01, B02.")]
        [SerializeField] private string _windowId = "V04";

        [Tooltip("Corte (HTML: corte).")]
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

        [Tooltip("Radial com foco: as peças dos anéis depois do ativo ficam esmaecidas (HTML: mesa.radial_foco).")]
        [SerializeField] private bool _radialFocus;

        [Tooltip("Folga do encaixe (HTML: mesa.encaixe).")]
        [SerializeField] private SnapTolerance _snap = SnapTolerance.Normal;

        [Tooltip("Restauro parcial: % do vidro que já vem no lugar, numa região que cresce pelas vizinhas (HTML: parcial).")]
        [SerializeField, Range(0, 100)] private int _partial;

        [Tooltip("Peças de vidro que chegam sujas (HTML: sujas): a mesa abre no preparar, com elas na bandeja de limpeza (D03).")]
        [SerializeField, Min(0)] private int _dirtyPieces;

        [Tooltip("Tipo da sujeira (HTML: tipo, pelo cômodo).")]
        [SerializeField] private DirtKind _dirtKind = DirtKind.Dust;

        [Tooltip("Limpeza rápida: uma varrida na bandeja limpa tudo (HTML: oficio.limpeza \"rapida\").")]
        [SerializeField] private bool _quickCleaning;

        [Tooltip("Gestos por clique: um clique na peça suja a limpa sozinha (HTML: acesso.gestos_clique).")]
        [SerializeField] private bool _clickGestures;

        [Tooltip("Ferramenta Pano macio: pano maior (40 px) e a varrida rápida (HTML: f.panoMacio()).")]
        [SerializeField] private bool _softCloth;

        [Tooltip("Solda curta: 5 juntas-chave (HTML: curto, flags.primeiraSolda).")]
        [SerializeField] private bool _shortSolder = true;

        [Tooltip("Solda automática: a mesa fecha uma junta a cada ,5 s (HTML: oficio.solda \"automatica\").")]
        [SerializeField] private bool _automaticSolder;

        [Tooltip("D04 · o lugar certo brilha quando a peça na mão chega perto (HTML: mesa.brilho).")]
        [SerializeField] private bool _rightSpotGlow = true;

        [Tooltip("Tutorial da primeira solda: volta mais lenta e faixa larga até a primeira gota (HTML: !flags.gwSoldaTut).")]
        [SerializeField] private bool _solderTutorial;

        [Tooltip("Tempo dos gestos da solda (HTML: acesso.tempo_gestos).")]
        [SerializeField] private GestureTime _gestureTime = GestureTime.Normal;

        [Tooltip("Polimento depois da solda (HTML: oficio.polimento): à mão, a casa passa o pano em 1,7 s, ou pular.")]
        [SerializeField] private PolishMode _polishMode = PolishMode.Gesture;

        [Tooltip("Semente da encomenda: sorteia o restauro parcial e as sujas (HTML: semente).")]
        [SerializeField, Min(0)] private int _orderSeed = 7;

        [Header("D02 · mesa de corte")]
        [Tooltip("A tela da mesa de corte (implementa ICuttingScreen).")]
        [SerializeField] private MonoBehaviour _cuttingScreen;

        [Tooltip("A entrada da câmera da mesa, desligada enquanto a mesa de corte está aberta.")]
        [SerializeField] private TableCameraInput _cameraInput;

        [Tooltip("O cursor do gamepad da mesa, desligado enquanto a mesa de corte está aberta.")]
        [SerializeField] private TableGamepadCursor _gamepadCursor;

        [Tooltip("HTML: oficio.corte \"automatica\": a casa corta e as peças vão direto aos montes.")]
        [SerializeField] private bool _houseCuts;

        [Tooltip("A10 · movimento reduzido na mesa de corte.")]
        [SerializeField] private bool _cuttingReducedMotion;

        [Tooltip("A10 · movimento reduzido no pulso do localizador e do brilho da última peça (HTML: R.movReduzido).")]
        [SerializeField] private bool _toolsReducedMotion;

        [Header("D08 · barra de ferramentas")]
        [Tooltip("A barra de ferramentas e o Estojo (implementa IBenchToolbar).")]
        [SerializeField] private MonoBehaviour _toolbar;

        [Tooltip("E08 · o cartão de ferramenta nova (implementa IToolCardScreen); sem ele, o cartão conta como visto " +
                 "na hora.")]
        [SerializeField] private MonoBehaviour _toolCard;

        [Tooltip("D11 · a seta da rolagem pela borda e o mapa da mesa grande (implementa IBenchMap).")]
        [SerializeField] private MonoBehaviour _map;

        [Tooltip("D11 · os avisos do canto (implementa IBenchNotices); sem ele, os avisos não aparecem.")]
        [SerializeField] private MonoBehaviour _notices;

        private readonly TableNotices _noticeQueue = new TableNotices();

        [Tooltip("D11 · a cintilação do segredo e os papeizinhos soltos (implementa IBenchSecret).")]
        [SerializeField] private MonoBehaviour _secretView;

        [Tooltip("D11 · o painel do fim da mesa (IBenchEndPanel; HTML: ua, .t06-fim).")]
        [SerializeField] private MonoBehaviour _endPanel;

        [Tooltip("D11 · a barra do topo da mesa: o título, o relógio e o contador (IBenchTopBar; HTML: .t06-topo).")]
        [SerializeField] private MonoBehaviour _topBar;

        [Tooltip("D11 · HTML: mesa.contador \"ligado\": o contador de peças na barra do topo.")]
        [SerializeField] private bool _counterOption = true;

        [Tooltip("D04 · a barra de fases da mesa (IBenchPhases; HTML: .t06-fases).")]
        [SerializeField] private MonoBehaviour _phases;

        [Tooltip("D03 · a tela do preparar (IBenchPrepare; HTML: .t06-prep): os rótulos, o \"Limpar tudo\" e o \"Montar já\".")]
        [SerializeField] private MonoBehaviour _prepare;

        [Tooltip("D04 · a barra de dicas da montagem (IBenchHints; HTML: .gw-dicas).")]
        [SerializeField] private MonoBehaviour _hints;

        [Tooltip("D10 · o rótulo do girar (IBenchGestureLabel; HTML: a pílula do A5 acima do arco).")]
        [SerializeField] private MonoBehaviour _gestureLabel;

        [Tooltip("D05 · as telas que somem no momento de janela (HTML: #palco.gw103-jan: os filhos da .t06 menos o " +
                 "tampo e a frente, a #camada-sobre, os avisos e os papeizinhos).")]
        [SerializeField] private UIDocument[] _momentHidden;

        [Tooltip("D13 · o rótulo \"VIDROS\" da tampa da caixa de vidros (IBenchBoxLabel; HTML: _desenharCaixaVidros).")]
        [SerializeField] private MonoBehaviour _boxLabel;

        [Tooltip("H · os símbolos de cor sobre as peças (IBenchSymbols; HTML: _desenharPeca com r.simbolos).")]
        [SerializeField] private MonoBehaviour _symbols;

        [Tooltip("H · a opção Símbolos de cor (HTML: acesso.simbolos, padrão desligados): segurar Alt mostra o símbolo " +
                 "da família sobre cada vidro solto. Campo do Inspector até as opções (E11, H).")]
        [SerializeField] private bool _colorSymbols;

        private readonly List<(double2 At, ColorSymbol Symbol)> _symbolsShown = new List<(double2, ColorSymbol)>();

        private bool _momentHiding;

        private bool _hintsGamepad;
        private CameraCorner _cameraCorner;

        private TableSecret _secret;
        private TableTimer _timer;
        private bool _completeSeen;
        private double _sealIn = -1;
        private double _endIn = -1;
        private (BenchStage, int, bool, PolishMode, BenchTable) _phasesKey;
        private readonly TablePaperNotes _papers = new TablePaperNotes();
        private readonly TableCleanHint _cleanHint = new TableCleanHint();

        [Tooltip("D08 · o trilho de montes (implementa IBenchPiles).")]
        [SerializeField] private MonoBehaviour _piles;

        [Tooltip("D08 · os tapetes de feltro dos montes (implementa IBenchMats), compostos por baixo das peças soltas.")]
        [SerializeField] private MonoBehaviour _mats;

        [Tooltip("D08 · a lupa na tela (implementa IBenchMagnifier).")]
        [SerializeField] private MonoBehaviour _magnifier;

        [Tooltip("D08 · a câmera da lupa da mesa.")]
        [SerializeField] private TableMagnifierCamera _magnifierCamera;

        [Tooltip("D08 · a peça contra a luz na tela (implementa IBenchCloseUp).")]
        [SerializeField] private MonoBehaviour _closeUp;

        [Tooltip("Vitrais que já passaram pela bancada (HTML: de.ferrNiv): 1 libera espalhar e juntar, 2 o chumbo.")]
        [SerializeField, Min(0)] private int _toolLevel = 2;

        [Tooltip("Ferramentas compradas na Glass Co. (L01–L05; HTML: f.tem).")]
        [SerializeField] private string[] _ownedTools = new string[0];

        [Tooltip("Compradas que chegam no pacote de amanhã (HTML: de.pacote).")]
        [SerializeField] private string[] _packageTools = new string[0];

        [Tooltip("HTML: mesa.localizador (\"comprado\" fora dos presets).")]
        [SerializeField] private ToolAccess _locatorAccess = ToolAccess.Bought;

        [Tooltip("HTML: mesa.lupa (\"comprada\" fora dos presets).")]
        [SerializeField] private ToolAccess _magnifierAccess = ToolAccess.Bought;

        [Tooltip("HTML: mesa.bandejas: Montes pela cor (L01) e pela forma (L02) ligados sempre, comprados ou nunca.")]
        [SerializeField] private ToolAccess _pileHelpAccess = ToolAccess.Bought;

        [Tooltip("A mesa é do jeito Aconchego (HTML: f.s.presetBase === \"aconchego\"): mostra \"Arrumar a mesa\". " +
                 "Na mesa de uma encomenda vem das opções do jogo (ApplyToolOptions, D09).")]
        [SerializeField] private bool _cozyPreset;

        [Tooltip("D11 · a mesa é o Desafio de verdade (HTML: f.mesaDesafio, BenchRecords.IsChallengeTable): completar " +
                 "põe o selo de latão no vitral. Na mesa do jogo vem das opções.")]
        [SerializeField] private bool _challengeTable;

        [Tooltip("HTML: mesa.referencia: o desenho a 25% no tabuleiro, no cartão do canto (o padrão da mesa normal) ou nenhum.")]
        [SerializeField] private ReferenceMode _reference = ReferenceMode.Window;

        [Tooltip("D10 · HTML: mesa.mao_guia \"ligada\": a mão-guia mostra a primeira peça depois de 5 s parado. " +
                 "Até as opções do jogo entrarem na bancada.")]
        [SerializeField] private bool _guideHandOption = true;

        [Tooltip("D10 · a camada que desenha a mão-guia (pode faltar).")]
        [SerializeField] private TableGuideHandLayer _guideLayer;

        [Tooltip("D10 · a camada que desenha as mãos dos gestos (pode faltar).")]
        [SerializeField] private TableGestureHandLayer _gestureLayer;

        [Tooltip("D10 · HTML: ftxQ, a fila em que a Ada apresenta as ferramentas uma a uma, com o bilhete ao lado do " +
                 "botão. Desligada, a barra mostra tudo.")]
        [SerializeField] private bool _toolIntro;

        [Tooltip("D10 · HTML: ftxTut, o tutorial de 3 peças da primeira encomenda: o objetivo e a borda só depois da " +
                 "terceira peça.")]
        [SerializeField] private bool _toolTutorial;

        [Tooltip("Preços da Glass Co. até o conteúdo do jogo entrar na bancada (HTML: FERR).")]
        [SerializeField] private ToolPrice[] _toolPrices =
        {
            new ToolPrice("L01", 110), new ToolPrice("L02", 90), new ToolPrice("L03", 150), new ToolPrice("L04", 80),
            new ToolPrice("L05", 60),
        };

        private readonly List<BenchTool> _pressed = new List<BenchTool>();
        private bool _lowPower;
        private readonly PilesPanel _pilesPanel = new PilesPanel();
        private readonly List<PileRow> _pileRowPool = new List<PileRow>();
        private readonly Dictionary<TablePile, PileRow> _pileRows = new Dictionary<TablePile, PileRow>();
        private bool _wasAssembling;
        private readonly List<MatView> _matViews = new List<MatView>();
        private readonly LocatorMarks _locatorMarks = new LocatorMarks();
        private TablePiece _locatorPiece;
        private double2[][] _locatorPath;
        private Vector2[][] _locatorCanvas;
        private readonly SelectionMarks _marks = new SelectionMarks();
        private readonly ReferenceCard _referenceCard = new ReferenceCard();

        private BenchTable _table;
        private TableGuideHand _guideHand;
        private bool _guideAssembling;
        private TablePiece _guideHeld;
        private TableGestureHand _gestureHand;
        private bool _gesturePreparing;
        private bool _gestureStroking;
        private TableSolder _gestureSolder;
        private IReadOnlyList<double2> _gesturePath;
        private TablePiece _gestureHeld;
        // HTML: f.s, o estado do jogo que a mesa lê e grava (Init); a cena de teste usa um próprio, só enquanto roda.
        private GameState _state = new GameState();
        // D10, D11 · HTML: f.soMontar(), a encomenda E01 e f.economia; na mesa do jogo vêm das opções (OpenOrder).
        private IReadOnlyDictionary<int, string> _keptDirt; // HTML: sujeiraMantida, só ao recomeçar
        private BenchTableSave _saved; // HTML: salvo, a mesa guardada ao levantar
        private string _orderTitle;
        private string _orderClient;
        private bool _soloAssembly;
        private bool _firstOrder;
        private bool _freeTable;
        private bool _showClock = true;
        private bool _coins = true;
        private ToolCardQueue _cards;
        private const string SoftClothId = "L05"; // HTML: panoMacio, tem("L05")
        private readonly TableEdgeScroll _edgeScroll = new TableEdgeScroll();
        private readonly MinimapPicture _mapPicture = new MinimapPicture();
        private double _mapDrawnAt = double.NegativeInfinity;
        private string _cardAsked;
        private bool _cardOpen;
        private double _heldSince = -1;
        private ToolIntro _intro = new ToolIntro(new GameState(), new ToolIntroSetup());
        private double _introClock;
        private double _introDue = -1;
        private bool _introResume;
        private BenchStage? _introStage;
        private int _introDone;
        private bool _objectiveOn;
        private TablePiece _lastFit;
        private AdaNote _note;
        private IReadOnlyList<string> _noteFor;
        private TableCloth _cloth;
        private TableCleaning _cleaning;
        private TableSolder _solder;
        private TablePolish _polish;
        private bool _windowFramed;
        private StainedGlass _glass;
        private BenchCut _benchCut;
        private CuttingTable _cutting;
        private CuttingSheetTextures _cuttingSheets;
        private bool _dirty;

        /// <summary>A mesa aberta, ou null.</summary>
        public BenchTable Table => _table;

        /// <summary>D11 · o segredo da mesa aberta (HTML: E3, V5).</summary>
        public TableSecret Secret => _secret;

        /// <summary>D11 · o relógio da mesa aberta e as ajudas usadas (HTML: h1 e F1).</summary>
        public TableTimer Timer => _timer;

        /// <summary>
        /// D11 · o painel do fim da mesa com o tempo registrado, ou null antes dele (HTML: ua e ds → registrarTempo).
        /// </summary>
        public TableEndSummary EndSummary { get; private set; }

        /// <summary>D11 · a mesa é o Desafio de verdade (HTML: f.mesaDesafio); vale para a próxima mesa completa.</summary>
        public bool ChallengeTable
        {
            get => _challengeTable;
            set => _challengeTable = value;
        }

        /// <summary>O vitral da mesa aberta, ou null.</summary>
        public StainedGlass Glass => _glass;

        /// <summary>D02 · a encomenda da mesa: as folhas e o cortado (HTML: E.folhas, E.cortado).</summary>
        public BenchOrderRecord Record { get; set; } = new BenchOrderRecord();

        /// <summary>D02 · a mesa de corte aberta por cima da bancada, ou null.</summary>
        public CuttingTable Cutting => _cutting;

        /// <summary>Id do vitral; trocar abre a mesa de novo, com uma encomenda nova.</summary>
        public string WindowId
        {
            get => _windowId;
            set
            {
                _windowId = value;
                Record = new BenchOrderRecord();
                Show();
            }
        }

        /// <summary>D02 · a casa corta sozinha (HTML: oficio.corte); vale ao abrir a mesa.</summary>
        public bool HouseCuts
        {
            get => _houseCuts;
            set => _houseCuts = value;
        }

        /// <summary>D03 · quantas peças chegam sujas; trocar abre a mesa de novo.</summary>
        public int DirtyPieces
        {
            get => _dirtyPieces;
            set
            {
                _dirtyPieces = value;
                Show();
            }
        }

        /// <summary>D10 · a mão-guia do montar, ou null (sem a opção, já vista neste corte, pega ou com a mesa completa).</summary>
        public TableGuideHand GuideHand => _guideHand;

        /// <summary>D10 · a opção da mão-guia (HTML: mesa.mao_guia); ligar faz nascer a mão, desligar a apaga.</summary>
        public bool GuideHandOption
        {
            get => _guideHandOption;
            set
            {
                if (_guideHandOption == value) return;
                _guideHandOption = value;
                // HTML: a opção ligada chama j7; desligada, s2 = null.
                if (value && _input != null && _input.Assembling) StartGuideHand();
                else SetGuideHand(null);
            }
        }

        /// <summary>D10 · a mão do gesto na mesa, ou null (HTML: H).</summary>
        public TableGestureHand GestureHand => _gestureHand;

        /// <summary>D10 · os gestos já feitos (HTML: f.s.flags.maoGesto).</summary>
        public IReadOnlyCollection<string> GestureHandsDone => _state.GestureHandsDone;

        /// <summary>D10 · os cortes em que a mão-guia já saiu, pelo id do HTML (HTML: f.s.flags.maoGuia).</summary>
        public IReadOnlyCollection<string> GuideHandSeen => _state.GuideHandCuts;

        /// <summary>D10 · a fila das ferramentas que a Ada apresenta na mesa aberta (HTML: ftxA).</summary>
        public ToolIntro Intro => _intro;

        /// <summary>
        /// O estado que a mesa lê e grava: as ferramentas apresentadas, as mãos, os segredos, os recordes e os selos
        /// (HTML: f.s). Na casa é o do jogo (<see cref="Init"/>); na cena de teste, um próprio.
        /// </summary>
        public GameState IntroState => _state;

        /// <summary>
        /// Liga a mesa ao estado do jogo, antes do <see cref="OpenOrder"/>: o que ela grava fica nele, e as ferramentas
        /// compradas, as do pacote e o Pano macio vêm dele (HTML: f.s, f.tem, NV.pkgWay, f.panoMacio).
        /// </summary>
        public void Init(GameState state)
        {
            _state = state ?? new GameState();
            _cards?.Abort();
            _cards = null;
        }

        /// <summary>D11 · o relógio aparece na barra do topo (HTML: J1, economia === "recordes").</summary>
        public bool ClockShown => _showClock;

        /// <summary>D10 · liga a fila da Ada (HTML: ftxQ); trocar abre a mesa de novo.</summary>
        public bool ToolIntroOn
        {
            get => _toolIntro;
            set
            {
                _toolIntro = value;
                Show();
            }
        }

        /// <summary>D10 · liga o tutorial de 3 peças (HTML: ftxTut); trocar abre a mesa de novo.</summary>
        public bool ToolTutorial
        {
            get => _toolTutorial;
            set
            {
                _toolTutorial = value;
                Show();
            }
        }

        /// <summary>D06 · a solda da mesa aberta, depois que ela fica completa; null antes.</summary>
        public TableSolder Solder => _solder;

        /// <summary>
        /// D05 · o momento de janela está em curso (<see cref="TableWindowMoment.Active"/>): a interface da mesa fica
        /// escondida.
        /// </summary>
        public bool WindowMoment => _table != null && TableWindowMoment.Active(_table.CompleteTime);

        /// <summary>D07 · o polimento da mesa, depois da solda; null antes e depois de sair.</summary>
        public TablePolish Polish => _polish;

        /// <summary>D07 · o polimento acabou e o pó saiu: a mesa seguiria para o cs (HTML: seguir).</summary>
        public bool PolishDone { get; private set; }

        /// <summary>D03 · a etapa de preparar e o pano da mesa aberta, ou null.</summary>
        public TableCleaning Cleaning => _cleaning;

        /// <summary>Número de peças pedido (o corte usa o tamanho mais perto); trocar abre a mesa de novo.</summary>
        public int Size
        {
            get => _size;
            set
            {
                _size = value;
                Record = new BenchOrderRecord();
                Show();
            }
        }

        /// <summary>O corte da mesa; trocar abre a mesa de novo.</summary>
        public CutKind Cut
        {
            get => _cut;
            set
            {
                _cut = value;
                Record = new BenchOrderRecord();
                Show();
            }
        }

        private void Start()
        {
            if (_showOnStart) Show();
        }

        // HTML: t5(corte, tamanho, escala); a escala curta da encomenda (E.escalaCurta).
        private bool _shortScale;

        // A mesa foi aberta pela casa para uma encomenda (HTML: T06 com enc); o fim avisa a casa e não abre o painel.
        private bool _orderTable;
        private bool _orderFinished;

        /// <summary>
        /// A mesa da encomenda acabou: 650 ms depois do polimento a bancada devolve o vitral à casa (HTML: cs → be(o) →
        /// __gwHook.benchDone). Só na mesa aberta por <see cref="OpenOrder"/>; a mesa livre abre o painel do fim.
        /// </summary>
        public event System.Action OrderFinished;

        /// <summary>A mesa foi aberta para uma encomenda (<see cref="OpenOrder"/>).</summary>
        public bool OrderTable => _orderTable;

        /// <summary>
        /// Abre a mesa da encomenda com o que a casa calculou (HTML: L.ir("T06", { enc }) → new C7 com as opções da mesa e
        /// do ofício): o vitral, o corte, o tamanho, as sementes, a sujeira, as opções da mesa e o acesso às ferramentas.
        /// <paramref name="record"/> é o registro da encomenda no estado do jogo (as folhas e o cortado do D02);
        /// <paramref name="title"/> e <paramref name="client"/>, o título dela e o nome do cliente na língua do jogo
        /// (HTML: M2[enc].titulo e B3[cliente].nome).
        /// </summary>
        public void OpenOrder(string stainedGlass, string cut, int size, bool shortScale, TableSetup setup,
            BenchToolOptions tools, BenchTableOptions options, BenchOrderRecord record, string title = null, string client = null)
        {
            _orderTitle = title;
            _orderClient = client;
            _windowId = stainedGlass.ToUpperInvariant();
            _cut = CutKinds.FromHtmlId(cut);
            _size = size;
            _shortScale = shortScale;
            _seed = unchecked((int)setup.Seed);
            _orderSeed = unchecked((int)setup.PieceSeed);
            _partial = setup.PartialPercent;
            _dirtyPieces = setup.DirtyCount;
            _dirtKind = setup.DirtKind;
            _rotation = setup.Rotation;
            _flips = setup.Flips;
            _clusters = setup.Clusters;
            _snap = setup.Snap;
            _reference = setup.Reference;
            _keptDirt = setup.KeptDirt;
            _saved = setup.Saved;
            ApplyTableOptions(options);
            _locatorAccess = tools.Locator;
            _magnifierAccess = tools.Magnifier;
            _pileHelpAccess = tools.PileHelp;
            _cozyPreset = tools.Cozy;
            _toolLevel = tools.Level;
            _toolIntro = tools.Intro;
            _toolTutorial = tools.Tutorial;
            _soloAssembly = tools.SoloAssembly;
            _guideHandOption = tools.GuideHand;
            _challengeTable = tools.Challenge;
            _showClock = tools.CountsRecords;
            _coins = !tools.CountsRecords;
            _firstOrder = tools.FirstOrder;
            _freeTable = tools.Free;
            _ownedTools = _state.OwnedTools.ToArray();
            _packageTools = _state.Package.Concat(_state.PackagesMailed).ToArray();
            _softCloth = _state.OwnedTools.Contains(SoftClothId);
            Record = record ?? new BenchOrderRecord();
            _orderTable = true;
            Show();
        }

        /// <summary>D04 · a mesa como está, para guardar ao levantar; null sem mesa (HTML: b1).</summary>
        public BenchTableSave SaveTable() =>
            _table?.Save(_rig != null ? _rig.Model : null, _cleaning.Stage, _timer);

        // D09 · as opções do jogo no lugar dos campos do Inspector.
        private void ApplyTableOptions(BenchTableOptions o)
        {
            _automaticSolder = o.AutomaticSolder;
            _shortSolder = o.ShortSolder;
            _solderTutorial = o.SolderTutorial;
            _rightSpotGlow = o.RightSpotGlow || o.FirstTableGlow && (_firstOrder || _toolTutorial);
            _polishMode = o.Polish;
            _houseCuts = o.HouseCuts;
            _clickGestures = o.ClickGestures;
            _gestureTime = o.GestureTime;
            _colorSymbols = o.ColorSymbols;
            _figuresOn = o.Figures;
            _radialFocus = o.RadialFocus;
            _counterOption = o.Counter;
            _cuttingReducedMotion = o.ReducedMotion;
            _toolsReducedMotion = o.ReducedMotion;
            if (_toolCard is IToolCardScreen toolCard) toolCard.ReducedMotion = o.ReducedMotion;
            _cameraCorner = o.CameraCorner;
            SetLowPower(o.LowPower);
            if (_rig != null) _rig.ReducedMotion = o.ReducedMotion;
            if (_input != null) _input.ToggleHold = o.ToggleHold;
            if (_cameraInput != null) _cameraInput.InvertWheel = o.InvertWheel;
            if (_surface == null) return;
            _surface.Lit = o.LightTable;
            _surface.HighContrast = o.HighContrast;
            _surface.SilhouetteVisible = o.Silhouette;
        }

        /// <summary>H · liga ou desliga o baixo consumo na mesa aberta (HTML: setOpcao, R.baixoConsumo).</summary>
        public void SetLowPower(bool on)
        {
            _lowPower = on;
            if (_rig != null) _rig.LowPower = on;
            if (_polish != null) _polish.LowPower = on;
            if (_surface == null) return;
            _surface.LowPower = on;
            if (_surface.SolderLayer != null) _surface.SolderLayer.LowPower = on;
        }

        private void OnEnable()
        {
            if (_input != null)
            {
                _input.Changed += Sync;
                _input.PointerActive += OnPointerActive;
                _input.Changed += OnBenchInput;
                _input.AidUsed += OnAidUsed;
                _input.ToolUsed += OnToolUsed;
                _input.Undone += OnUndone;
            }
            if (_toolCard is IToolCardScreen card) card.Confirmed += OnCardConfirmed;
            if (_endPanel is IBenchEndPanel end) end.Back += OnEndBack;
            if (_topBar is IBenchTopBar top) top.ClockPressed += OnClockPressed;
            if (_prepare is IBenchPrepare prep)
            {
                prep.CleanAllPressed += OnCleanAllPressed;
                prep.AssemblePressed += OnAssemblePressed;
            }
            if (_map is IBenchMap map) map.MapPressed += OnMapPressed;
            if (_piles is IBenchPiles piles)
            {
                piles.Command += OnPileCommand;
                piles.PieceTaken += OnPieceTaken;
                if (_input != null) _input.Piles = piles;
            }
            if (_toolbar is IBenchToolbar bar)
            {
                bar.ToolClicked += OnToolClicked;
                bar.ShowAll += OnShowAll;
                bar.SelectionCommand += OnSelectionCommand;
            }
        }

        private void OnDisable()
        {
            if (_input != null)
            {
                _input.Changed -= Sync;
                _input.PointerActive -= OnPointerActive;
                _input.Changed -= OnBenchInput;
                _input.AidUsed -= OnAidUsed;
                _input.ToolUsed -= OnToolUsed;
                _input.Undone -= OnUndone;
            }
            if (_toolCard is IToolCardScreen card) card.Confirmed -= OnCardConfirmed;
            if (_endPanel is IBenchEndPanel end) end.Back -= OnEndBack;
            if (_topBar is IBenchTopBar top) top.ClockPressed -= OnClockPressed;
            if (_prepare is IBenchPrepare prep)
            {
                prep.CleanAllPressed -= OnCleanAllPressed;
                prep.AssemblePressed -= OnAssemblePressed;
            }
            if (_map is IBenchMap map) map.MapPressed -= OnMapPressed;
            if (_piles is IBenchPiles piles)
            {
                piles.Command -= OnPileCommand;
                piles.PieceTaken -= OnPieceTaken;
            }
            if (_toolbar is IBenchToolbar bar)
            {
                bar.ToolClicked -= OnToolClicked;
                bar.ShowAll -= OnShowAll;
                bar.SelectionCommand -= OnSelectionCommand;
            }
        }

        private void OnDestroy() => _cuttingSheets?.Dispose();

        private void OnToolClicked(BenchTool tool) => _input?.UseTool(tool);

        private void OnShowAll() => _input?.ShowAllPieces();

        private void OnPileCommand(PileCommand command) => _input?.PileCommand(command);

        private void OnPieceTaken(int piece, Vector2 pixel, bool byPad) => _input?.TakeFromPile(piece, pixel, byPad);

        // D08 · HTML: t06-sel-espalhar, t06-sel-juntar e o ✕ da barra da seleção.
        private void OnSelectionCommand(SelectionCommand command)
        {
            if (_input == null) return;
            switch (command)
            {
                case SelectionCommand.SpreadHere:
                    _input.SpreadSelectionHere();
                    break;
                case SelectionCommand.GatherHere:
                    _input.GatherSelectionHere();
                    break;
                case SelectionCommand.NewPile:
                    _input.NewPileFromSelection();
                    break;
                default:
                    _input.ClearSelection();
                    break;
            }
        }

        /// <summary>D08 · as ferramentas da Glass Co. compradas (L01–L05), para a cena de teste e os testes.</summary>
        public string[] OwnedTools
        {
            get => _ownedTools;
            set => _ownedTools = value ?? new string[0];
        }

        /// <summary>D08 · a mesa do preset Aconchego, que mostra "Arrumar a mesa" (para a cena de teste e os testes).</summary>
        public bool CozyPreset
        {
            get => _cozyPreset;
            set => _cozyPreset = value;
        }

        /// <summary>
        /// D09 · as ferramentas da loja e o "Arrumar a mesa" pelas opções do jogo (<see cref="Glasswright.Core.Flow.OrderTableOpening.Tools"/>),
        /// no lugar dos campos do Inspector.
        /// </summary>
        public void ApplyToolOptions(BenchToolOptions tools)
        {
            if (tools == null) return;
            _locatorAccess = tools.Locator;
            _magnifierAccess = tools.Magnifier;
            _pileHelpAccess = tools.PileHelp;
            _cozyPreset = tools.Cozy;
        }

        /// <summary>D08 · a opção da referência (HTML: mesa.referencia); trocar abre a mesa de novo.</summary>
        public ReferenceMode Reference
        {
            get => _reference;
            set
            {
                _reference = value;
                Show();
            }
        }

        /// <summary>D08 · o nível de bancada que libera as ferramentas (HTML: de.ferrNiv).</summary>
        public int ToolLevel
        {
            get => _toolLevel;
            set => _toolLevel = value;
        }

        // D08 · HTML: R1 e N1, os botões da barra e os apertados; a barra some com a mesa de corte e no momento de
        // janela. Os montes ficam fora até a sua fatia.
        private void UpdateToolbar()
        {
            // D08 · a referência na mesa (HTML: refModo): o desenho no tabuleiro e a margem da mesa grande.
            var reference = _table?.Reference;
            if (_surface != null) _surface.ReferenceOnBoard = reference != null && reference.OnBoard;
            if (_rig != null) _rig.Model.ReferenceWindowOpen = reference != null && reference.WindowOpen;
            if (!(_toolbar is IBenchToolbar bar)) return;
            if (_table == null || _cutting != null || WindowMoment || _input == null)
            {
                bar.Show(null, null);
                bar.SetAdaNote(null);
                bar.SetNewTools(null);
                bar.SetObjective(false);
                bar.SetSelection(null);
                bar.SetReference(null);
                (_piles as IBenchPiles)?.Show(null);
                ShowMats(null);
                ShowLocator(false);
                ShowMagnifier(false);
                ShowCloseUp(false);
                if (_input != null) _input.Blocked = false;
                return;
            }
            _input.Blocked = bar.KitOpen;

            var setup = new BenchToolbarSetup
            {
                Level = _toolLevel,
                ReferenceOn = reference.ButtonVisible,
                Locator = _locatorAccess,
                Magnifier = _magnifierAccess,
                Cleaning = _input.HasDirt,
                Coins = _coins,
                Owned = _ownedTools,
                Package = _packageTools,
                Price = id =>
                {
                    foreach (var p in _toolPrices)
                        if (p.Id == id)
                            return p.Price;
                    return 0;
                },
            };
            // D10 · HTML: ftxA_vis nos botões de R1; os trancados da loja só com a borda à vista (gw103_barraExtra).
            var buttons = BenchToolbar.Buttons(setup).Where(b => b.Locked || Ported(b.Tool))
                .Where(b => _intro.Visible(b.Locked ? ToolIntro.Border : ToolIntro.IdOf(b.Tool))).ToList();
            bar.Show(buttons, BenchToolbar.Kit(setup));
            bar.SetNewTools(_intro.NewButtons());
            bar.SetAdaNote(Note());
            bar.SetObjective(_objectiveOn);

            _pressed.Clear();
            if (_table.Filter == TableFilter.Border || _table.Filter == TableFilter.Corners)
                _pressed.Add(BenchTool.Border);
            if (_table.Filter == TableFilter.Lead) _pressed.Add(BenchTool.Lead);
            if (_input.ClothOn) _pressed.Add(BenchTool.Cloth);
            if (reference.Pressed) _pressed.Add(BenchTool.Reference);
            UpdatePiles();
            if (_input.PilesShown) _pressed.Add(BenchTool.Piles);
            UpdateLocator();
            if (_table.Locator.Piece != null) _pressed.Add(BenchTool.Locator);
            _input.CanMagnify = BenchToolbar.Available(_magnifierAccess, BenchToolbar.MagnifierId, _ownedTools);
            if (_input.MagnifierOn) _pressed.Add(BenchTool.Magnifier);
            ShowMagnifier(_input.MagnifierOn && _input.Assembling);
            ShowCloseUp(_input.Assembling);
            bar.SetState(_pressed, _input.Assembling ? _table.Filter : TableFilter.None);
            bar.SetSelection(SelectionMarks());
            bar.SetReference(ReferenceCard(reference));
        }

        // D08 · HTML: gwRCr e C5, o canto e o cartão, só na montagem; o desenho com a luz da mesa em Z · min(2, pxr).
        private ReferenceCard ReferenceCard(TableReference reference)
        {
            var assembling = _input.Assembling;
            var c = _referenceCard;
            c.Corner = reference.CornerVisible(assembling);
            c.Frame = reference.CornerFrame(assembling);
            c.Shown = reference.Pressed;
            c.Card = reference.CardVisible(assembling);
            c.Art = null;
            var glass = _surface != null ? _surface.Glass : null;
            if (c.Card && glass != null && _rig != null)
            {
                var scale = TableReference.ThumbScale(glass.Width, glass.Height) * math.min(2, _rig.PixelRatio);
                c.Art = _surface.ReferenceThumbnail(scale);
                var r = TableReference.ThumbRect(glass.Width, glass.Height);
                c.ArtRect = new Rect((float)r.x, (float)r.y, (float)r.z, (float)r.w);
            }
            return c;
        }

        // D08 · HTML: o desenho do canvas com G, t2 e selecao: a caixa de cada selecionada na tela, o retângulo e o
        // laço em curso; e as, a barra com 2 ou mais.
        private SelectionMarks SelectionMarks()
        {
            _marks.Clear();
            if (_rig == null) return _marks;
            var cam = _rig.Model;
            // D08 · HTML: a prévia das sugestões, até 400 peças do grupo que não estão num monte.
            if ((_piles as IBenchPiles)?.SuggestionPreview is PileSuggestionGroup group && _input.Suggestions != null)
            {
                var shown = 0;
                foreach (var p in _input.Suggestions.Preview(group))
                {
                    if (p.Pile != null) continue;
                    if (++shown > 400) break;
                    var b = TableScatter.PieceBox(p, _table.BoardScale, p.Position);
                    var a = cam.WorldToScreen(b.xy);
                    var c = cam.WorldToScreen(b.xy + b.zw);
                    _marks.Hints.Add(Rect.MinMaxRect((float)a.x, (float)a.y, (float)c.x, (float)c.y));
                }
            }
            var selection = _input.Selection;
            if (selection == null) return _marks;
            foreach (var p in selection.Pieces)
            {
                var b = TableScatter.PieceBox(p, _table.BoardScale, p.Position);
                var a = cam.WorldToScreen(b.xy);
                var c = cam.WorldToScreen(b.xy + b.zw);
                _marks.Boxes.Add(Rect.MinMaxRect((float)a.x, (float)a.y, (float)c.x, (float)c.y));
            }
            if (_input.Marquee is var (from, to))
            {
                var lo = math.min(from, to);
                var hi = math.max(from, to);
                _marks.Marquee = Rect.MinMaxRect((float)lo.x, (float)lo.y, (float)hi.x, (float)hi.y);
            }
            foreach (var q in _input.Lasso) _marks.Lasso.Add(new Vector2((float)q.x, (float)q.y));
            _marks.Count = selection.Count;
            _marks.ShowBar = _input.SelectionBarVisible;
            return _marks;
        }

        // D08 · HTML: entrar, ao chegar à montagem o trilho aparece se há peças guardadas; n1 e ca, fora da solda e do
        // polimento. O painel é refeito a cada quadro sem alocar: as linhas são reaproveitadas.
        private void UpdatePiles()
        {
            var assembling = _input.Assembling;
            if (assembling && !_wasAssembling && _table.Piles.Stored > 0) _input.PilesShown = true;
            _wasAssembling = assembling;
            var view = _piles as IBenchPiles;
            if (view == null && !(_mats is IBenchMats)) return;

            var panel = _pilesPanel;
            panel.Rows.Clear();
            _pileRows.Clear();
            var all = _table.Piles.All;
            for (var i = 0; i < all.Count; i++)
            {
                if (_pileRowPool.Count <= i) _pileRowPool.Add(new PileRow());
                var row = _pileRowPool[i];
                var pile = all[i];
                row.Id = pile.Id;
                row.Name = pile.Name;
                row.Base = pile.Base;
                row.Swatch = pile.Swatch;
                row.Pattern = pile.Pattern;
                row.HasMat = pile.Mat != null;
                row.OnMat = 0;
                row.Pieces.Clear();
                panel.Rows.Add(row);
                _pileRows[pile] = row;
            }
            var stored = 0;
            var pieces = _table.Pieces;
            for (var i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                if (p.Pile != null && !p.Placed && _pileRows.TryGetValue(p.Pile, out var row))
                {
                    row.Pieces.Add(i);
                    stored++;
                }
                else if (!p.Placed && !p.Held && !p.OffTable && _table.Piles.MatOf(p) is TablePile mat &&
                         _pileRows.TryGetValue(mat, out var onMat))
                    onMat.OnMat++;
            }
            panel.Stored = stored;
            // D08 · HTML: ajuda(), Montes pela cor (L01) e pela forma (L02); "Arrumar a mesa" só no Aconchego.
            _input.SuggestByColor = BenchToolbar.Available(_pileHelpAccess, "L01", _ownedTools);
            _input.SuggestByShape = BenchToolbar.Available(_pileHelpAccess, "L02", _ownedTools);
            panel.CanSuggest = _input.SuggestByColor || _input.SuggestByShape;
            panel.CanTidy = _input.SuggestByColor && _cozyPreset;
            panel.CanUndo = _table.History.CanUndo;
            panel.Lit = _surface != null && _surface.Lit;
            panel.Thumb ??= i => _surface != null && _table != null && i < _table.Pieces.Count
                ? _surface.PileThumb(_table.Pieces[i])
                : default;
            view?.Remember(panel);
            ShowMats(panel);
            if (view == null) return;
            if (!_input.PilesShown || _solder != null || _polish != null)
            {
                _input.CloseSuggestions();
                view.Show(null);
                return;
            }
            view.Show(panel);
        }

        // D08 · HTML: k2 e o passo da mesa. Sem o localizador à mão (a opção ou a compra), ele se apaga; o pulso anda
        // com a mesa (atualizar, loc.t += dt).
        private void UpdateLocator()
        {
            var on = BenchToolbar.Available(_locatorAccess, BenchToolbar.LocatorId, _ownedTools);
            _input.CanLocate = on;
            if (!on) _table.Locator.Clear();
            _table.Locator.Advance(Time.deltaTime);
            ShowLocator(on);
        }

        // D08 · HTML: Cs, com w e f.disponivel("lupa") e S === "montar", e ftq_etiquetaLupa: a mesa aumentada em volta do
        // ponteiro e a etiqueta do vidro da peça sob ele (encaixada ou solta).
        private void ShowMagnifier(bool on)
        {
            if (!(_magnifier is IBenchMagnifier view)) return;
            var pointer = on && _input != null ? _input.Pointer : null;
            var lens = _magnifierCamera != null ? _magnifierCamera.Render(pointer) : null;
            if (lens == null || pointer == null)
            {
                view.Show(null, Vector2.zero, null);
                return;
            }
            var piece = TableMagnifier.PieceUnder(_table, _rig.Model.ScreenToWorld(pointer.Value));
            var glass = TableMagnifier.GlassOf(piece);
            var label = glass == null ? null : view.Label(glass, FamilyId(TableMagnifier.FamilyOf(piece)));
            view.Show(lens, new Vector2((float)pointer.Value.x, (float)pointer.Value.y), label);
        }

        // D08 · HTML: ws, a peça I erguida com o desenho aceso, Z = max(2 · cam.z, 220 / O), no ponteiro preso à
        // tela, e ftq_etiquetaClose. Fora da montagem a peça desce.
        private void ShowCloseUp(bool assembling)
        {
            if (!(_closeUp is IBenchCloseUp view)) return;
            if (!assembling) _input?.CloseUp.Clear();
            var piece = _input?.CloseUp.Piece;
            var thumb = piece != null && _surface != null ? _surface.PileThumb(piece) : default;
            var pointer = _input?.Pointer;
            if (thumb.Texture == null || pointer == null || _rig == null)
            {
                view.Hide();
                return;
            }
            var z = TableCloseUp.Scale(math.max(thumb.Size.x, thumb.Size.y), _rig.Model.Zoom);
            var w = thumb.Size.x * z;
            var h = thumb.Size.y * z;
            var c = TableCloseUp.Center(pointer.Value, w, h);
            var glass = TableMagnifier.GlassOf(piece);
            var label = glass != null && _magnifier is IBenchMagnifier names
                ? names.Label(glass, FamilyId(TableMagnifier.FamilyOf(piece)))
                : null;
            // HTML: rotate((enc ? 0 : rot) · π/2) e verso só solta.
            view.Show(thumb, new Vector2((float)c.x, (float)c.y), new Vector2((float)w, (float)h),
                piece.Placed ? 0 : piece.Rotation, !piece.Placed && piece.Back, label);
        }

        // HTML: fam, as chaves de FTQ_CORES.
        private static string FamilyId(ColorFamily? family) => family switch
        {
            ColorFamily.Reds => "vermelhos",
            ColorFamily.Yellows => "amarelos",
            ColorFamily.Greens => "verdes",
            ColorFamily.Blues => "azuis",
            ColorFamily.Purples => "roxos",
            ColorFamily.Neutrals => "neutros",
            _ => null,
        };

        // D08 · HTML: desenhar, o brilho de ultimaPeca e o _desenharLocalizador, logo antes dos tapetes e com a câmera.
        // O brilho vem só na montagem com o localizador, quando falta uma peça fora da mão; guardada num monte, o HTML
        // pisca o monte (fica para depois, Docs/desvios.md).
        private void ShowLocator(bool on)
        {
            if (!(_mats is IBenchMats mats)) return;
            var m = _locatorMarks;
            m.Clear();
            if (on && _table != null && _rig != null && _input != null && _input.Assembling && _table.CompleteTime < 0)
            {
                var cam = _rig.Model;
                var z = (float)cam.Zoom;
                var last = TableLocator.LastPiece(_table);
                if (last != null && !last.OffTable)
                {
                    var h = TableLocator.LastPulse(Time.time, _toolsReducedMotion);
                    m.HasLast = true;
                    m.LastCenter = CanvasPoint(last.Position, cam);
                    m.LastRadius = (float)(TableLocator.Radius(_table, last) * TableLocator.LastRadiusFactor) * z;
                    m.LastFill = Rgba(TableLocator.StrokeRgb, TableLocator.LastFillAlpha(h));
                    m.LastStroke = Rgba(TableLocator.LastStrokeRgb, TableLocator.LastStrokeAlpha(h));
                    m.LastWidth = (float)TableLocator.RegionWidth * z;
                }
                var loc = _table.Locator;
                if (loc.Piece != null && loc.Step > 0)
                {
                    var r = loc.Pulse(_toolsReducedMotion);
                    if (loc.Step < 3)
                    {
                        m.HasRegion = true;
                        m.Region = Canvas(loc.Region(), cam);
                        m.RegionRadius = (float)TableLocator.RegionRadius * z;
                        m.RegionWidth = (float)TableLocator.RegionWidth * z;
                        m.RegionFill = Rgba(TableLocator.FillRgb, TableLocator.FillAlpha(r));
                        m.RegionStroke = Rgba(TableLocator.StrokeRgb, TableLocator.StrokeAlpha(r));
                    }
                    else
                    {
                        if (_locatorPiece != loc.Piece)
                        {
                            _locatorPiece = loc.Piece;
                            _locatorPath = TableLocator.TargetPath(_table, loc.Piece);
                            _locatorCanvas = _locatorPath.Select(line => new Vector2[line.Length]).ToArray();
                        }
                        for (var i = 0; i < _locatorPath.Length; i++)
                        {
                            var line = _locatorPath[i];
                            var pts = _locatorCanvas[i];
                            for (var k = 0; k < line.Length; k++) pts[k] = CanvasPoint(line[k], cam);
                            m.Outline.Add(pts);
                        }
                        m.OutlineClosed = !loc.Piece.IsLead;
                        var w = TableLocator.GlowWidth(r);
                        var a = TableLocator.GlowAlpha(r);
                        foreach (var layer in TableLocator.GlowLayers)
                            m.OutlineLayers.Add(((float)(w * layer.x) * z,
                                Rgba(TableLocator.StrokeRgb, a * layer.y)));
                    }
                }
            }
            AddLeadGrowth(m);
            _rightSpot.Update(_table, _rightSpotGlow && _input != null && _input.Assembling, Time.unscaledTime,
                _toolsReducedMotion);
            AddRightSpot(m);
            AddSnapGlows(m);
            mats.ShowLocator(m, (float)(_rig != null ? _rig.PixelRatio : 1));
            if (_surface != null) _surface.Mats = mats.Layer;
        }

        // O alvo de cada peça com efeito, no mundo e no canvas (reaproveitados; a mesa nova limpa).
        private readonly Dictionary<TablePiece, (double2[][] World, Vector2[][] Canvas)> _targetPaths =
            new Dictionary<TablePiece, (double2[][], Vector2[][])>();

        private BenchTable _targetPathsTable;

        // D13 · HTML: gw10_chumbo, o chumbo que fecha em volta de cada vidro que encaixa (,42 s).
        private V10LeadGrowth _leadGrowth = new V10LeadGrowth();

        private static readonly int3 LeadOuterRgb = new int3(38, 36, 44), LeadCoreRgb = new int3(75, 73, 84);

        // D13 · HTML: gw10_chumbo, para cada peça que fecha: gw10_traco no pathAlvo com setLineDash([L·e, L + 4]) e
        // largura g·(1 + ,25·(1 − e)), depois o brilho #FFE9B8 somado com alfa ,35·(1 − k). Vai na camada dos tapetes,
        // antes do clarão do contato, com alfa comum (como os outros efeitos do encaixe).
        private void AddLeadGrowth(LocatorMarks m)
        {
            if (_table == null || _rig == null || _surface == null || !_surface.V10Active) return;
            var cam = _rig.Model;
            var z = cam.Zoom;
            var leadWidth = V10Lead.Width(_glass, _table.BoardScale);
            foreach (var p in _leadGrowth.Growing)
            {
                var k = _leadGrowth.Progress(p);
                var world = TableLocator.TargetPath(_table, p);
                var g = leadWidth * V10LeadGrowth.WidthFactor(k);
                var part = V10LeadGrowth.Partial(world,
                    V10LeadGrowth.DashLength(k, V10LeadGrowth.Perimeter(world)));
                var trace = m.AddGlow();
                foreach (var line in part) trace.Lines.Add(line.Select(q => CanvasPoint(q, cam)).ToArray());
                trace.Layers.Add(((float)(g * V10Lead.PieceOuter * z), Rgba(LeadOuterRgb, 1)));
                trace.Layers.Add(((float)(g * V10Lead.PieceCore * z), Rgba(LeadCoreRgb, 1)));
                var shine = m.AddGlow();
                var shift = new double2(g * V10Lead.PieceHighlightOffset);
                foreach (var line in part) shine.Lines.Add(line.Select(q => CanvasPoint(q - shift, cam)).ToArray());
                shine.Layers.Add(((float)(V10Lead.Highlight(g, V10Lead.PieceHighlight) * z),
                    Rgba(new int3(255), V10Lead.PieceHighlightAlpha)));
                var glow = m.AddGlow();
                glow.Closed = true;
                foreach (var line in world) glow.Lines.Add(line.Select(q => CanvasPoint(q, cam)).ToArray());
                glow.Layers.Add(((float)(leadWidth * V10LeadGrowth.GlowWidth * z),
                    Rgba(V10LeadGrowth.GlowRgb, V10LeadGrowth.GlowAlpha(k))));
            }
        }

        /// <summary>O brilho do lugar certo (para os testes).</summary>
        internal RightSpotGlow RightSpot => _rightSpot;

        private readonly RightSpotGlow _rightSpot = new RightSpotGlow();

        // D04 · HTML: _ftxAlvo, o preenchimento e o d6 sobre o pathAlvo.
        private void AddRightSpot(LocatorMarks m)
        {
            if (_rightSpot.Piece == null || _rig == null) return;
            var g = AddTargetGlow(m, _rightSpot.Piece);
            g.Fill = Rgba(RightSpotGlow.FillRgb, _rightSpot.FillAlpha);
            foreach (var layer in TableLocator.GlowLayers)
                g.Layers.Add(((float)(RightSpotGlow.Width * layer.x * _rig.Model.Zoom),
                    Rgba(RightSpotGlow.StrokeRgb, _rightSpot.StrokeAlpha * layer.y)));
        }

        // Um contorno novo com o alvo da peça.
        private GlowOutline AddTargetGlow(LocatorMarks m, TablePiece piece)
        {
            if (_targetPathsTable != _table)
            {
                _targetPaths.Clear();
                _targetPathsTable = _table;
            }
            if (!_targetPaths.TryGetValue(piece, out var path))
            {
                var world = TableLocator.TargetPath(_table, piece);
                _targetPaths[piece] = path = (world, world.Select(l => new Vector2[l.Length]).ToArray());
            }
            var cam = _rig.Model;
            var g = m.AddGlow();
            g.Closed = !piece.IsLead;
            for (var i = 0; i < path.World.Length; i++)
            {
                var line = path.World[i];
                var pts = path.Canvas[i];
                for (var k = 0; k < line.Length; k++) pts[k] = CanvasPoint(line[k], cam);
                g.Lines.Add(pts);
            }
            return g;
        }

        // D04 · HTML: _desenharPisca (o clarão do contato, com o preenchimento) e _desenharFx do encaixe (o contorno que
        // some), ambos d6 sobre o pathAlvo. Compostos com alfa comum na camada dos tapetes, como o localizador.
        private void AddSnapGlows(LocatorMarks m)
        {
            if (_table == null || _rig == null) return;
            var z = (float)_rig.Model.Zoom;
            foreach (var e in _table.Effects)
            {
                if (e.Kind == SnapEffectKind.Light || !e.Started) continue;
                var flash = e.Kind == SnapEffectKind.Flash;
                if (flash && e.FlashStrength <= 0) continue;
                var g = AddTargetGlow(m, e.Piece);
                g.Late = !flash;
                var rgb = flash ? (_surface == null || _surface.Lit ? SnapEffect.FlashLitRgb : SnapEffect.FlashUnlitRgb)
                    : SnapEffect.SnapRgb;
                if (flash) g.Fill = Rgba(SnapEffect.FlashFillRgb, e.FlashFillAlpha);
                foreach (var layer in TableLocator.GlowLayers)
                    g.Layers.Add(((float)(e.OutlineWidth * layer.x) * z, Rgba(rgb, e.OutlineAlpha * layer.y)));
            }
        }

        private static Vector2 CanvasPoint(double2 world, TableCamera cam) =>
            new Vector2((float)(world.x * cam.Zoom + cam.X), (float)(world.y * cam.Zoom + cam.Y));

        private static Color Rgba(int3 rgb, double alpha) =>
            new Color(rgb.x / 255f, rgb.y / 255f, rgb.z / 255f, (float)alpha);

        // D08 · HTML: _desenharTapetes, depois das camadas e antes das soltas, fora com o vitral completo. A aba usa a
        // largura do nome que a view mediu (HTML: _largAlca).
        private void ShowMats(PilesPanel panel)
        {
            if (!(_mats is IBenchMats mats)) return;
            _matViews.Clear();
            if (panel != null && _table != null && _rig != null && _table.CompleteTime < 0)
            {
                var cam = _rig.Model;
                var z = cam.Zoom;
                foreach (var pile in _table.Piles.WithMats)
                {
                    var w = mats.LabelWidth(pile.Id);
                    if (w > 0) pile.HandleLabelWidth = w;
                    var m = pile.Mat.Value;
                    var h = _table.Piles.Handle(pile, z);
                    _matViews.Add(new MatView(pile.Id, Canvas(m, cam), Canvas(h, cam), (float)z,
                        pile.Swatch ?? "#8A7A66", pile.Pattern, _pileRows.TryGetValue(pile, out var row) ? row.OnMat : 0,
                        _input != null && _input.HoverHandle == pile.Id));
                }
            }
            mats.ShowMats(_matViews, panel, (float)(_rig != null ? _rig.PixelRatio : 1));
            if (_surface != null) _surface.Mats = mats.Layer;
        }

        // Um retângulo do mundo no canvas sem a inclinação (a mesa inclina a camada inteira).
        private static Rect Canvas(double4 r, TableCamera cam) =>
            new Rect((float)(r.x * cam.Zoom + cam.X), (float)(r.y * cam.Zoom + cam.Y), (float)(r.z * cam.Zoom),
                (float)(r.w * cam.Zoom));

        // As ferramentas já portadas (D08, fatias 2, 4, 5 e 6): as outras entram com as suas fatias.
        private static bool Ported(BenchTool tool) => tool == BenchTool.Border || tool == BenchTool.Spread ||
                                                      tool == BenchTool.Gather || tool == BenchTool.Lead ||
                                                      tool == BenchTool.Cloth || tool == BenchTool.Reference ||
                                                      tool == BenchTool.Piles || tool == BenchTool.Locator ||
                                                      tool == BenchTool.Magnifier;

        private void OnValidate() => _dirty = true;

        private void Update()
        {
            if (_dirty)
            {
                _dirty = false;
                Record = new BenchOrderRecord();
                Show();
            }
            UpdateCutting();
            UpdateToolbar();
            // D03 · HTML: Vs, a escala das peças, o pano (sujeira, brilho, gestos) e o montar sozinho.
            if (_cleaning != null && _rig != null && CleaningBusy())
            {
                _cleaning.Update(Time.deltaTime, _rig.Model);
                Sync();
            }
            // HTML: o passo da mesa com completo: tCompleto += dt até a mesa acender inteira, e até a solda.
            if (_table != null && _table.CompleteTime >= 0 && (_table.CompletionGlow < 1 || _solder == null))
            {
                _table.AdvanceCompletion(Time.deltaTime);
                Sync();
            }
            // D05 · HTML: ns → gw103_janela, na última peça: a câmera enquadra o tabuleiro grande (de uma vez no
            // movimento reduzido).
            if (_table != null && _table.CompleteTime >= 0 && !_windowFramed && _rig != null)
            {
                _windowFramed = true;
                _rig.Model.FocusWindow(_table.Setup.ReducedMotion);
                EndAssembly();
            }
            // D06 · HTML: o passo do montar com completo chama ca depois do momento de janela; depois, r2.atualizar.
            if (_table != null && _solder == null && TableSolder.Due(_table.CompleteTime)) BeginSolder();
            UpdateGuideHand();
            UpdateGestureHand();
            UpdateIntro();
            UpdateMap();
            UpdateSecret();
            UpdateTimer();
            UpdateTopBar();
            UpdatePhases();
            UpdatePrepare();
            UpdateHints();
            UpdateGestureLabel();
            UpdateMomentHidden();
            UpdateBoxLabel();
            UpdateSymbols();
            // D13 · HTML: atualizar, a luz da mesa segue o progresso.
            if (_table != null)
            {
                _table.AdvanceLight(Time.deltaTime);
                if (_surface != null) _surface.TableLight = (float)_table.Light;
                // D04 · HTML: atualizar, a peça na mão sobe e inclina; a que saiu da mão volta ao chão.
                // D04 · o aperto e o puxão da peça na mão, e o pairar da solta sob o ponteiro.
                var lifted = _table.AdvanceLift(Time.deltaTime);
                var hovered = _rig != null && _input != null && _table.AdvanceHover(Time.deltaTime, _input.Pointer,
                    _rig.Model, _input.Assembling);
                // D04 · a luz de cada peça segue o tabuleiro em ,06 s e pulsa ao acender (HTML: ftq_imgPeca).
                var lit = _table.AdvancePieceLight(Time.deltaTime);
                var settling = _table.AdvanceSettle(Time.deltaTime);
                // D04 · HTML: atualizar, fx.t += dt (o contorno, o clarão e o acender do encaixe).
                var effects = _table.AdvanceSnapEffects(Time.deltaTime);
                // D04 · HTML: atualizar, solto.t e respira.t.
                var popping = _table.AdvancePop(Time.deltaTime);
                // D13 · HTML: gw10_chumbo, t − _g10.
                var leading = _surface != null && _surface.V10Active && _leadGrowth.Advance(_table, Time.deltaTime);
                if (lifted || hovered || lit || settling || effects || popping || leading) Sync();
            }
            if (_noticeQueue.Advance(Time.unscaledDeltaTime)) (_notices as IBenchNotices)?.Show(_noticeQueue.Shown);
            _solder?.Update(Time.deltaTime);
            _polish?.Update(Time.deltaTime);
            // HTML: o passo da mesa leva o brilho da rede e a abertura da caixa de vidros.
            if (_table == null || _rig == null || _table.Kind != CutKind.Structure || _table.GlassBoxOpen >= 1 ||
                _table.NetworkShine < 0)
                return;
            _table.AdvanceGlassBox(Time.deltaTime, _rig.Model);
            Sync();
        }

        /// <summary>Corta o vitral escolhido, abre a mesa (HTML: new C7) e põe as peças na superfície.</summary>
        public void Show()
        {
            if (_surface == null || _catalog == null) return;
            var glass = _catalog.Get(_windowId);
            if (glass == null) return;
            _glass = glass;
            _solder = null;
            SetGuideHand(null);
            _guideAssembling = false;
            _guideHeld = null;
            SetGestureHand(null);
            _gesturePreparing = false;
            _gestureStroking = false;
            _gestureSolder = null;
            _gesturePath = null;
            _gestureHeld = null;
            if (_table != null)
            {
                _table.Rotated -= OnRotated;
                _table.Snapped -= OnSnapped;
            }
            CloseCutting();
            _windowFramed = false;
            _edgeScroll.Reset();
            _mapDrawnAt = double.NegativeInfinity;
            _noticeQueue.Clear();
            (_notices as IBenchNotices)?.Show(_noticeQueue.Shown);
            _papers.Clear();
            (_secretView as IBenchSecret)?.ShowNotes(_papers.Shown);
            EndPolish();
            PolishDone = false;
            _orderFinished = false;
            if (_surface.SolderLayer != null) _surface.SolderLayer.Solder = null;
            // HTML: t5(corte, tamanho, escala); o chumbo não tem tabela, cada célula é uma peça.
            var size = BenchSizeRules.TableSize(_cut.HtmlId(), _size, _shortScale) ?? _size;
            var cut = CutGenerator.Generate(glass, _cut, size,
                _figuresOn && _figures != null ? _figures.Set : null);
            _benchCut = cut;
            _leadGrowth = new V10LeadGrowth();
            _table = new BenchTable(glass, cut, new TableSetup
            {
                Seed = (uint)_seed, Rotation = _rotation, Flips = _flips, Snap = _snap, Clusters = _clusters,
                RadialFocus = _radialFocus, ReducedMotion = true, PieceSeed = (uint)_orderSeed,
                PartialPercent = _partial, DirtyCount = _dirtyPieces, DirtKind = _dirtKind, Reference = _reference,
                KeptDirt = _keptDirt, Saved = _saved, CameraCorner = _cameraCorner,
            });
            if (_cloth != null) _cloth.Rubbed -= OnClothRubbed;
            _cloth = new TableCloth(_table);
            _cloth.Rubbed += OnClothRubbed;
            if (_cleaning != null) _cleaning.CleanHint -= OnCleanHint;
            _cleaning = new TableCleaning(_table, _cloth, _quickCleaning, _clickGestures, _softCloth);
            _cleaning.CleanHint += OnCleanHint;
            _table.Rotated += OnRotated;
            _table.Snapped += OnSnapped;
            // D11 · HTML: h1 = m?.tempo || 0 e F1 = new Set(m?.ajudas || []); a cena de teste não guarda a mesa, a da encomenda sim.
            _timer = new TableTimer(_saved?.Seconds ?? 0, _saved?.Aids);
            _completeSeen = _table.Complete;
            _sealIn = -1;
            _endIn = -1;
            EndSummary = null;
            (_endPanel as IBenchEndPanel)?.Show(null);
            SetBenchInput(!_cardOpen);
            // D11 · HTML: E3 = L0(t), d0 com f.s.segredos[t.id] e ga = 2 + random · 3.
            _secret = new TableSecret(_table, glass, IntroState.Secrets.ContainsKey(glass.Id),
                TableSecret.TwinkleStartMin + UnityEngine.Random.value * TableSecret.TwinkleStartRange);
            if (_rig != null) _rig.SetHome(_table.HomeZoom, _table.BigTableZoom);
            // D02 · HTML: o gancho da bancada; gw10_aplicarFolhas(m.v, E.folhas) antes de tudo.
            var cutting = BenchCutting.Applies(glass, _cut);
            var start = cutting ? BenchCutting.Start(Record, _table, _houseCuts) : CuttingStart.None;
            _surface.Show(cutting ? SheetOptions.Apply(glass, Record.Sheets) : glass, _cut, cut.Pieces, cut.Panels);
            if (_rig != null)
            {
                if (_saved != null) _rig.Model.Restore(_saved.CameraZoom, _saved.CameraX, _saved.CameraY);
                _cleaning.Open(_rig.Model, _saved?.Stage);
            }
            if (_input != null) _input.Init(_table, _cleaning);
            if (start == CuttingStart.Piles && _rig != null) _table.LayoutCutPiles(_rig.Model, cut.Pieces);
            else if (start == CuttingStart.Open) OpenCutting();
            StartIntro();
            Sync();
        }

        // D02 · HTML: GW10.ui = gw10_mesaCorte(m, E, eid). O título da encomenda ainda não existe na cena de teste: vai o
        // id do vitral.
        private void OpenCutting()
        {
            if (!(_cuttingScreen is ICuttingScreen screen)) return;
            _cutting = new CuttingTable(BenchCutting.Patterns(_table, _benchCut.Pieces), Record.Sheets,
                _cuttingReducedMotion, BenchCutting.FromClient(_table));
            var polygons = new Dictionary<int, IReadOnlyList<double2[]>>();
            foreach (var p in _cutting.Families.SelectMany(f => _cutting.Layout(f).Spots))
                polygons[p.Pattern.Piece] = _benchCut.Pieces[p.Pattern.Piece].Piece.Polygons;
            var art = new CuttingArt(_glass, polygons);
            _cuttingSheets?.Dispose();
            _cuttingSheets = _surface != null ? _surface.CuttingSheets(art) : null;
            screen.Open(_cutting, art, _orderTitle ?? _glass.Id, _cuttingSheets);
            SetBenchInput(false);
        }

        // D02 · HTML: concluir (folhas e cortado na encomenda, o vitral repintado, os montes) e fechar (a tela some e a
        // bancada volta a receber a entrada).
        private void UpdateCutting()
        {
            if (_cutting == null) return;
            if (_cutting.Finished && !Record.CutDone)
            {
                BenchCutting.Finish(Record, _cutting);
                _surface.Show(SheetOptions.Apply(_glass, Record.Sheets), _cut, _benchCut.Pieces, _benchCut.Panels);
                if (_rig != null) _table.LayoutCutPiles(_rig.Model, _benchCut.Pieces);
                Sync();
            }
            if (_cutting.Closed) CloseCutting();
        }

        private void CloseCutting()
        {
            if (_cutting == null) return;
            if (_cuttingScreen is ICuttingScreen screen && screen.Table == _cutting) screen.Close();
            _cutting = null;
            _cuttingSheets?.Dispose();
            _cuttingSheets = null;
            SetBenchInput(!_cardOpen);
        }

        private void SetBenchInput(bool on)
        {
            if (_input != null) _input.enabled = on;
            if (_cameraInput != null) _cameraInput.enabled = on;
            if (_gamepadCursor != null) _gamepadCursor.enabled = on;
        }

        // D06 · HTML: ca, a etapa de soldar com o plano das juntas pelas peças da mesa (V7).
        private void BeginSolder()
        {
            _cleaning?.BeginSolder(_rig != null ? _rig.Model : null);
            var plan = SolderJoints.Plan(_glass, _table.Pieces.Count, _shortSolder);
            _solder = new TableSolder(plan, _automaticSolder, _clickGestures, _solderTutorial, _gestureTime);
            _solder.Ended += BeginPolish;
            _solder.TutorialFinished += () => _state.SolderTutorialDone = true; // HTML: flags.gwSoldaTut
            // E08 · HTML: prim && gwFerrCard("ferro", …, vale): o cartão do ferro na primeira solda, se ainda é a vez dele.
            var solder = _solder;
            if (_solderTutorial && _toolCard is IToolCardScreen)
                _cards?.Request("ferro", null, () => _polish == null && !_automaticSolder && _solder == solder &&
                                                      solder.State == SolderState.Waiting);
            if (_input != null) _input.SetSolder(_solder);
            if (_surface != null && _surface.SolderLayer != null)
            {
                _surface.SolderLayer.ReducedMotion = _table.Setup.ReducedMotion;
                _surface.SolderLayer.Solder = _solder;
            }
        }

        // D07 · HTML: aoFim → ftq_polir(v, cs). Sem polimento, segue direto (seguir()).
        private void BeginPolish()
        {
            var solder = _solder;
            if (solder == null || _table == null) return;
            if (!TablePolish.Applies(_polishMode, false))
            {
                PolishDone = true;
                return;
            }
            var origin = TableBoardFit.For(_glass).Origin;
            var dust = new PolishDust(_glass, _cut, PolishPoint.From(solder.Plan, origin));
            _polish = new TablePolish(dust, _polishMode, _table.Setup.ReducedMotion, _lowPower);
            _polish.Closed += OnPolishClosed;
            _cleaning?.BeginPolish();
            if (_input != null) _input.SetPolish(_polish, origin);
            if (_surface != null && _surface.PolishLayer != null) _surface.PolishLayer.Show(_polish, _glass, origin);
        }

        private void OnPolishClosed()
        {
            EndPolish();
            PolishDone = true;
        }

        private void EndPolish()
        {
            if (_polish == null) return;
            _polish.Closed -= OnPolishClosed;
            _polish = null;
            if (_input != null) _input.SetPolish(null, default);
            if (_surface != null && _surface.PolishLayer != null) _surface.PolishLayer.Hide();
        }

        // D10 · HTML: a fila nasce com a mesa (ftxQ, ftxTut, ftxA_disp com f.disponivel) e anda 400 ms depois.
        private void StartIntro()
        {
            // E08 · HTML: aborta, a mesa nova tira o cartão aberto sem contar como visto.
            _cards ??= new ToolCardQueue(_state);
            _cards.Abort();
            _cardAsked = null;
            _intro = new ToolIntro(_state, new ToolIntroSetup
            {
                Queue = _toolIntro,
                Tutorial = _toolTutorial,
                SoloAssembly = _soloAssembly,
                Level = _toolLevel,
                Cleaning = _input != null && _input.HasDirt,
                SoftCloth = _softCloth,
                ReferenceOn = _table.Reference.ButtonVisible,
                PilesByColor = BenchToolbar.Available(_pileHelpAccess, "L01", _ownedTools),
                PilesByShape = BenchToolbar.Available(_pileHelpAccess, "L02", _ownedTools),
                LocatorAvailable = BenchToolbar.Available(_locatorAccess, BenchToolbar.LocatorId, _ownedTools),
                MagnifierAvailable = BenchToolbar.Available(_magnifierAccess, BenchToolbar.MagnifierId, _ownedTools),
            });
            _introStage = null;
            _introDone = Done();
            _objectiveOn = false;
            _lastFit = null;
            _note = null;
            _noteFor = null;
            ScheduleIntro(ToolIntro.NextAfterSetup, false);
        }

        // HTML: v.feitas, as encaixadas sem as fixas do restauro.
        private int Done() => _table == null ? 0 : _table.Pieces.Count(p => p.Placed && !p.Fixed);

        private ToolIntroMoment IntroMoment()
        {
            var stage = _polish != null ? BenchStage.Polish
                : _solder != null ? BenchStage.Solder
                : _cleaning?.Stage ?? BenchStage.Assemble;
            return new ToolIntroMoment(stage, Done(), _table.CompleteTime >= 0, _cutting != null);
        }

        // HTML: os setTimeout da fila (ftxA_prox e ftxA_retomar); só o último agendado vale.
        private void ScheduleIntro(double delay, bool resume)
        {
            if (!_intro.On) return;
            _introDue = _introClock + delay;
            _introResume = resume;
        }

        // D10 · HTML: ftxA_quadro (o minuto do bilhete), y6/na ao entrar no montar e ftxA_retomar 450 ms depois, e is
        // (o objetivo some na primeira peça, com o "Isso.").
        private void UpdateIntro()
        {
            if (_table == null) return;
            _introClock += Time.deltaTime;
            var m = IntroMoment();
            if (_introStage != m.Stage)
            {
                var entering = _introStage.HasValue;
                _introStage = m.Stage;
                if (m.Stage == BenchStage.Assemble && _intro.ShowObjective(m.Done)) _objectiveOn = true;
                if (entering) ScheduleIntro(ToolIntro.ResumeDelay, true);
            }
            if (_introDue >= 0 && _introClock >= _introDue)
            {
                _introDue = -1;
                if (_introResume) _intro.Resume(m, _introClock);
                else _intro.Next(m, _introClock);
            }
            _intro.Tick(m, _introClock);
            // E08 · HTML: gwFerrCard, a fila pede o cartão e só segue no "Entendi" (sem a tela, segue na hora).
            if (_intro.PendingCard != null && _cardAsked != _intro.PendingCard)
            {
                if (_toolCard is IToolCardScreen)
                {
                    _cardAsked = _intro.PendingCard;
                    _cards.Request(_cardAsked, OnCardDone);
                }
                else _intro.ConfirmCard(_introClock);
            }
            UpdateCard();

            if (m.Done == _introDone) return;
            var up = m.Done > _introDone;
            _introDone = m.Done;
            if (!up || m.Finished || !_objectiveOn) return;
            _objectiveOn = false;
            _intro.ObjectiveDone();
            // HTML: ftxA_isso, o "Isso." 40 px acima da última peça encaixada, por 1,6 s.
            if (_lastFit != null && _rig != null && _toolbar is IBenchToolbar bar)
            {
                var at = _rig.Model.WorldToScreen(_lastFit.Target);
                bar.Float("bench.ada.isso", new Vector2((float)at.x, (float)at.y - 40), 1.6f);
            }
        }

        private void OnCardDone()
        {
            _cardAsked = null;
            _intro.ConfirmCard(_introClock);
        }

        // E08 · HTML: cartProx e SCR.cartao: um cartão por vez, depois que a mão solta o botão da mesa; aberto, o papel
        // cobre a mesa e segura o teclado.
        private void UpdateCard()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            var held = mouse != null && mouse.leftButton.isPressed || pad != null && pad.buttonSouth.isPressed;
            if (!held) _heldSince = -1;
            else if (_heldSince < 0) _heldSince = _introClock;
            _cards.Update(_introClock, _heldSince < 0 ? -1 : _introClock - _heldSince);
            var screen = _toolCard as IToolCardScreen;
            screen?.Show(_cards.Current);
            screen?.SetReady(_cards.ButtonReady(_introClock));
            var open = _cards.Current != null;
            if (open == _cardOpen) return;
            _cardOpen = open;
            SetBenchInput(!open && _cutting == null);
        }

        /// <summary>D11 · mostra o aviso da chave no canto (HTML: d2).</summary>
        public void ShowNotice(string key, string icon)
        {
            if (!(_notices is IBenchNotices view) || !(view.Text(key) is { } text)) return;
            if (_noticeQueue.Push(text, icon)) view.Show(_noticeQueue.Shown);
        }

        /// <summary>D11 · mostra um aviso com botão por <paramref name="seconds"/> segundos (HTML: B0).</summary>
        public void ShowActionNotice(string key, string icon, string actionKey, double seconds, System.Action action)
        {
            if (!(_notices is IBenchNotices view) || !(view.Text(key) is { } text)) return;
            _noticeQueue.ShowAction(text, icon, view.Text(actionKey), seconds, () =>
            {
                action();
                view.Show(_noticeQueue.Shown);
            });
            view.Show(_noticeQueue.Shown);
        }

        // D11 · HTML: d1, o aviso do passo desfeito com o ícone "girar" (p.t06.desfeito[nome] || outro); sem passo, o
        // "Nada para desfazer." com o "info".
        private void OnUndone(string name)
        {
            if (!(_notices is IBenchNotices view)) return;
            var text = name == null
                ? view.Text("bench.undo.nada")
                : view.Text("bench.undo." + name) ?? view.Text("bench.undo.outro");
            if (text == null) return;
            if (_noticeQueue.Push(text, name == null ? "info" : "girar")) view.Show(_noticeQueue.Shown);
        }

        // D11 · HTML: Ftq.porQuadro, ftq_rolarBorda e ftq_mapa a cada quadro da mesa.
        private void UpdateMap()
        {
            var view = _map as IBenchMap;
            if (_table == null || _rig == null || _input == null)
            {
                view?.ShowArrow(default);
                view?.ShowMap(null);
                return;
            }
            var cam = _rig.Model;
            var legible = _table.Setup.LegibleTables;
            var assembling = _input.Assembling && _cutting == null;
            var active = TableEdgeScroll.Active(assembling, legible, _table.BigTableZoom, cam.TargetZoom, cam.HomeZoom);
            var move = _edgeScroll.Step(Time.deltaTime, active, _table.Held != null, _input.Pointer);
            // A peça arrastada anda o contrário no mundo e fica sob o ponteiro (HTML: p2.x −= dx/z).
            if (!move.Equals(double2.zero))
            {
                var moved = cam.Scroll(move);
                if (!moved.Equals(double2.zero))
                {
                    _table.CarryHeld(moved, cam.Zoom);
                    Sync();
                }
            }
            view?.ShowArrow(_edgeScroll.Arrow);
            if (view == null) return;
            if (!TableMinimap.Visible(legible, _table.BigTableZoom, assembling, _table.CompleteTime >= 0))
            {
                view.ShowMap(null);
                return;
            }
            var now = Time.unscaledTimeAsDouble;
            if (now - _mapDrawnAt < TableMinimap.RedrawEvery) return;
            _mapDrawnAt = now;
            var t = TableMinimap.Fit(_table.BigTableZoom.Value);
            _mapPicture.Board = ToRect(t.MapRect(TableLayout.Board));
            var placed = 0;
            _mapPicture.Pieces.Clear();
            foreach (var p in _table.Pieces)
            {
                if (p.Placed) placed++;
                else if (!p.OffTable && !p.InCleaningTray)
                {
                    var at = t.ToMap(p.Position);
                    _mapPicture.Pieces.Add(new Vector2((float)at.x, (float)at.y));
                }
            }
            _mapPicture.Glow = (float)TableMinimap.Glow(_table.Pieces.Count == 0 ? 0 : (double)placed / _table.Pieces.Count);
            var a = t.ToMap(cam.ScreenToWorld(double2.zero));
            var b = t.ToMap(cam.ScreenToWorld(new double2(TableLayout.ScreenWidth, TableLayout.ScreenHeight)));
            _mapPicture.View = new Rect((float)a.x, (float)a.y, (float)(b.x - a.x), (float)(b.y - a.y));
            view.ShowMap(_mapPicture);
        }

        // D11 · HTML: ir2, o clique no mapa centra a câmera no ponto, com os limites.
        private void OnMapPressed(Vector2 at)
        {
            if (_table?.BigTableZoom is not { } zl || _rig == null) return;
            _rig.Model.LookAt(TableMinimap.Fit(zl).ToWorld(new double2(at.x, at.y)));
            _mapDrawnAt = double.NegativeInfinity;
        }

        private static Rect ToRect(double4 r) => new Rect((float)r.x, (float)r.y, (float)r.z, (float)r.w);

        // E08 · HTML: SCR.cartao.act e key, o "Entendi" depois de ,6 s.
        private void OnCardConfirmed() => _cards?.Confirm(_introClock);

        // HTML: v.cb.encaixe, ftxA.ultima, ftxTut && ftxA_usou("referencia") e ftxA_prox 250 ms depois.
        private void OnSnapped(TablePiece piece)
        {
            _lastFit = piece;
            HintSecret(piece);
            _intro.PieceFitted();
            ScheduleIntro(ToolIntro.NextAfterFit, false);
        }

        // HTML: ftxA_usou e, se fechou o bilhete, ftxA_prox 700 ms depois.
        private void OnToolUsed(string tool)
        {
            if (_intro.Use(tool)) ScheduleIntro(ToolIntro.NextAfterUse, false);
        }

        // D11 · HTML: us e fs no passo da mesa, e ps no achado: guarda em f.s.segredos e põe o papel no ponteiro
        // (contra a luz) ou no motivo (lupa), 36 px acima.
        private void UpdateSecret()
        {
            var view = _secretView as IBenchSecret;
            if (_secret == null || _rig == null || _input == null)
            {
                view?.ShowTwinkle(Vector2.zero, 0, 0);
                return;
            }
            var cam = _rig.Model;
            var dt = Time.deltaTime;
            var closeUp = _input.CloseUp.Piece;
            var assembling = _input.Assembling;
            var spotBefore = _secret.Spot(cam);
            var how = _secret.Advance(dt, assembling, closeUp, _input.MagnifierOn && _input.CanMagnify,
                _input.Pointer, cam);
            if (how != null)
            {
                _secret.Record(IntroState, _glass.Id, _cut.HtmlId(), how);
                var at = how == TableSecret.ByLight || spotBefore == null
                    ? _input.Pointer ?? new double2(960, 540)
                    : spotBefore.Value.xy;
                var text = view?.Text("bench.secret.found", view.Text("bench.secret.motif." + _secret.MotifId));
                if (text != null)
                    _papers.Push(text, at - new double2(0, TableSecret.FoundLift), TableSecret.NoteSeconds(text));
            }
            var a = _secret.Twinkle(dt, assembling, closeUp != null, cam, _toolsReducedMotion, out var spot);
            view?.ShowTwinkle(new Vector2((float)spot.x, (float)spot.y), (float)TableSecret.TwinkleSize(spot.z),
                (float)a);
            _papers.Advance(Time.unscaledDeltaTime);
            view?.ShowNotes(_papers.Shown);
        }

        // D11 · HTML: ms, na primeira vez que a peça do motivo encaixa: o papel da dica no alvo dela, 34 px acima.
        private void HintSecret(TablePiece piece)
        {
            if (_secret == null || _rig == null || !(_secretView is IBenchSecret view)) return;
            if (!_secret.ShouldHint(piece, IntroState.SecretHintShown, _toolTutorial || _firstOrder)) return;
            var key = _input != null ? _input.CloseUpKey : null;
            if (string.IsNullOrEmpty(key)) key = view.Text("bench.secret.closeUp");
            var lens = BenchToolbar.Available(_magnifierAccess, BenchToolbar.MagnifierId, _ownedTools);
            var text = view.Text(lens ? "bench.secret.hintLens" : "bench.secret.hint", key);
            if (text == null) return;
            IntroState.SecretHintShown = true;
            var at = _rig.Model.WorldToScreen(piece.Target) - new double2(0, TableSecret.HintLift);
            _papers.Push(text, at, TableSecret.NoteSeconds(text));
        }

        private void OnClothRubbed() => OnToolUsed(ToolIntro.Cloth);

        // D03 · HTML: gw103_dicaLimpar, ao apertar uma peça suja na bandeja: o papel sobre o ponteiro.
        private void OnCleanHint(TablePiece piece)
        {
            if (!(_secretView is IBenchSecret view)) return;
            var text = view.Text("bench.prep.clothFirst");
            if (text == null || !_cleanHint.TryShow(Time.realtimeSinceStartupAsDouble)) return;
            _papers.Push(text, TableCleanHint.At(_input != null ? _input.Pointer : null), TableCleanHint.Seconds);
        }

        // HTML: ftxA_mostrarTag e ftxA_posTag: ao lado do botão, ou o do pano ao lado da bandeja (I1.x + I1.w + 64,
        // I1.y + 40 na mesa; + 56 e − 20 na tela).
        private AdaNote Note()
        {
            var group = _intro.Current;
            if (group == null) return _note = null;
            if (_noteFor != group || _note == null)
            {
                _noteFor = group;
                var head = group[0];
                _note = new AdaNote
                {
                    Id = ToolIntro.TagId(head),
                    Keys = head == ToolIntro.Cloth
                        ? new BenchTool[0]
                        : group.Select(ToolIntro.ButtonOf).Distinct().ToArray(),
                    Button = head == ToolIntro.Cloth ? (BenchTool?)null : ToolIntro.ButtonOf(head),
                };
            }
            if (_note.Button == null && _rig != null)
            {
                var tray = TableCleaning.Tray;
                var at = _rig.Model.WorldToScreen(new double2(tray.x + tray.z + 64, tray.y + 40));
                _note.Point = new Vector2((float)at.x + 56, (float)at.y - 20);
            }
            return _note;
        }

        // D10 · HTML: j7, a mão-guia nasce fora do modo livre, com a opção ligada e o corte sem ela vista.
        private void StartGuideHand()
        {
            SetGuideHand(null);
            if (_table == null || !TableGuideHand.Starts(_freeTable, _guideHandOption ? "ligada" : "desligada",
                    TableGuideHand.Seen(_state, _table.Kind)))
                return;
            SetGuideHand(new TableGuideHand(_table));
        }

        private void SetGuideHand(TableGuideHand hand)
        {
            _guideHand = hand;
            if (_guideLayer == null) return;
            _guideLayer.Hand = hand;
            if (_table != null) _guideLayer.ReducedMotion = _table.Setup.ReducedMotion;
        }

        // D10 · HTML: o passo do montar (s2.atualizar(dt)), o j7 ao entrar no montar (também depois do preparar, y6),
        // o pegar (s2.pegou e flags.maoGuia[corte]) e o ns da mesa completa (s2 = null).
        private void UpdateGuideHand()
        {
            if (_table == null || _input == null) return;
            var assembling = _input.Assembling && _table.CompleteTime < 0;
            if (assembling && !_guideAssembling) StartGuideHand();
            _guideAssembling = assembling;
            if (_table.CompleteTime >= 0 && _guideHand != null) SetGuideHand(null);
            if (_guideHand == null) return;
            var held = _table.Held;
            if (held != null && held != _guideHeld)
            {
                _guideHand.Grabbed();
                TableGuideHand.MarkSeen(_state, _table.Kind);
                SetGuideHand(null);
                _guideHeld = held;
                return;
            }
            _guideHeld = held;
            _guideHand.Advance(Time.deltaTime);
        }

        // D10 · HTML: k7, a mão do gesto nasce se o gesto ainda não foi feito e não há outra na mesa; a cena de teste
        // conta como mesa de encomenda (não modo livre).
        private void StartGesture(GestureKind kind)
        {
            if (_gestureHand != null || !TableGestureHand.Starts(kind, _freeTable, _state.GestureHandsDone)) return;
            SetGestureHand(new TableGestureHand(kind, _softCloth ? TableCloth.SoftClothRadius : TableCloth.DefaultRadius));
        }

        private void SetGestureHand(TableGestureHand hand)
        {
            _gestureHand = hand;
            if (_gestureLayer == null) return;
            _gestureLayer.Hand = hand;
            _gestureLayer.Target = CurrentGestureTarget;
            if (_table != null) _gestureLayer.ReducedMotion = _table.Setup.ReducedMotion;
        }

        // HTML: n0, o gesto feito (a mão some se é a dele; o varrer conta como limpar).
        private void GestureDone(GestureKind kind)
        {
            TableGestureHand.MarkDone(_state.GestureHandsDone, kind);
            if (_gestureHand != null && TableGestureHand.FlagOf(_gestureHand.Kind) == TableGestureHand.FlagOf(kind))
                SetGestureHand(null);
        }

        // HTML: o alvo de cada tipo (o.peca, o.pts): a primeira suja na bandeja, o caminho do ferro, a peça na mão.
        private GestureTarget CurrentGestureTarget()
        {
            if (_gestureHand == null || _table == null) return default;
            switch (_gestureHand.Kind)
            {
                case GestureKind.Clean:
                    var dirty = TableGestureHand.CleanPiece(_table);
                    return dirty != null ? TableGestureHand.PieceTarget(dirty, _table.BoardScale) : default;
                case GestureKind.Solder:
                    return _gesturePath != null ? GestureTarget.Path(_gesturePath) : default;
                case GestureKind.Rotate:
                    return _table.Held != null ? TableGestureHand.PieceTarget(_table.Held, _table.BoardScale) : default;
                default:
                    return default;
            }
        }

        // D10 · HTML: k7("limpar") ao entrar no preparar com peças sujas (varrer na limpeza rápida ou com o Pano macio),
        // n0("limpar") no começo de um traço do pano, e o y6 encerra a mão ao sair do preparar; k7("soldar") quando a
        // solda começa sem ser automática (encerrando a mão que estiver) e n0("soldar") quando o ferro desce numa junta;
        // k7("girar") ao pegar uma peça sozinha e girada com a rotação ligada, e a mão do girar some sem peça na mão.
        private void UpdateGestureHand()
        {
            if (_table == null || _cleaning == null) return;
            var preparing = _cleaning.Stage == BenchStage.Prepare;
            if (preparing && !_gesturePreparing && _cleaning.AnyDirty)
                StartGesture(TableGestureHand.CleanKind(_cleaning.Quick, _softCloth));
            if (!preparing && _gesturePreparing && IsCleanHand()) SetGestureHand(null);
            _gesturePreparing = preparing;

            var stroking = _cleaning.Stroking;
            if (stroking && !_gestureStroking && IsCleanHand()) GestureDone(GestureKind.Clean);
            _gestureStroking = stroking;

            if (_solder != _gestureSolder)
            {
                _gestureSolder = _solder;
                _gesturePath = _solder != null ? TableGestureHand.SolderPath(_solder.Plan) : null;
                if (_solder != null)
                {
                    SetGestureHand(null);
                    if (!_solder.Automatic) StartGesture(GestureKind.Solder);
                }
            }
            // O ferro desce pelo ponteiro; a tecla (KeyPress) não marca, como no HTML.
            if (_gestureHand?.Kind == GestureKind.Solder && _solder?.Held != null && !_solder.KeyboardUsed)
                GestureDone(GestureKind.Solder);

            var held = _table.Held;
            if (held != null && held != _gestureHeld && held.Cluster == null && held.Rotation != 0 &&
                _table.Setup.Rotation)
                StartGesture(GestureKind.Rotate);
            _gestureHeld = held;
            if (_gestureHand?.Kind == GestureKind.Rotate && held == null) SetGestureHand(null);

            _gestureHand?.Advance(Time.deltaTime);
        }

        private bool IsCleanHand() =>
            _gestureHand != null && (_gestureHand.Kind == GestureKind.Clean || _gestureHand.Kind == GestureKind.Sweep);

        // HTML: o v.girar embrulhado, sa("girar") && n0("girar").
        private void OnRotated(TablePiece piece) => GestureDone(GestureKind.Rotate);

        // HTML: pointermove e pointerdown do canvas, s2 && (s2.parado = 0).
        private void OnPointerActive()
        {
            _guideHand?.Moved();
            _timer?.NoteInput();
        }

        // D11 · HTML: notarEntrada, qualquer tecla ou clique que mexe na mesa tira o jogador do ócio.
        private void OnBenchInput() => _timer?.NoteInput();

        // D11 · HTML: o1, a ajuda entra em F1 e o fim deixa de ser "sem ajuda".
        private void OnAidUsed(string aid) => _timer?.Use(aid);

        // D11 · HTML: Vs conta h1 fora da solda, antes de completar, sem tela por cima (L.sobre: a mesa de corte ou o
        // cartão de ferramenta) e sem ócio; ns, na mesa completa: f.mesaDesafio && f.selar(t.id, r) e o aviso com o
        // ícone "selo" 900 ms depois (I2, sair da mesa, cancela: Show zera); no fim (PolishDone), ds registra o tempo
        // com semAjuda = !F1.size. O HTML só registra na mesa livre e no "só montar" (ua); a cena de teste não tem
        // encomenda, então registra sempre.
        private void UpdateTimer()
        {
            if (_timer == null || _table == null) return;
            _timer.Advance(Time.deltaTime, _solder != null, _table.Complete, _cutting != null || _cardOpen);
            if (_table.Complete && !_completeSeen)
            {
                _completeSeen = true;
                if (_challengeTable && BenchRecords.Seal(IntroState, _glass.Id, _cut.HtmlId()))
                    _sealIn = BenchRecords.SealNoticeDelay;
            }
            if (_sealIn >= 0)
            {
                _sealIn -= Time.unscaledDeltaTime;
                if (_sealIn < 0 && _notices is IBenchNotices view)
                {
                    var text = view.Text("bench.seal", view.Text("glass.name." + _glass.Id) ?? _glass.Id);
                    if (text != null && _noticeQueue.Push(text, "selo")) view.Show(_noticeQueue.Shown);
                }
            }
            // HTML: cs, 650 ms depois do polimento: ua, o painel do fim (ds registra o tempo); com ele aberto a mesa não
            // recebe a entrada (HTML: if (a2) return).
            if (PolishDone && EndSummary == null && !_orderFinished && _endIn < 0)
            {
                _state.FirstSolderDone = true; // HTML: cs, flags.primeiraSolda = false
                _endIn = TableEndSummary.Delay;
            }
            if (_endIn < 0) return;
            _endIn -= Time.unscaledDeltaTime;
            if (_endIn >= 0) return;
            if (_orderTable)
            {
                // HTML: ua/ds só na mesa livre; a encomenda vai a be(o), sem painel do fim nem recorde.
                _orderFinished = true;
                SetBenchInput(false);
                OrderFinished?.Invoke();
                return;
            }
            EndSummary = TableEndSummary.Register(IntroState, _glass.Id, _cut.HtmlId(), _table.Pieces.Count, _timer);
            if (!(_endPanel is IBenchEndPanel panel)) return;
            panel.Show(EndSummary);
            SetBenchInput(false);
        }

        // D11 · a barra do topo (HTML: .t06-topo): some com a mesa de corte por cima e no momento de janela (a interface
        // da mesa sai). O relógio só aparece quando o jogo conta recordes (HTML: J1); a cena de teste o mostra sempre.
        private void UpdateTopBar()
        {
            if (!(_topBar is IBenchTopBar bar)) return;
            if (_table == null || _glass == null || _cutting != null || WindowMoment)
            {
                bar.SetTitle(null, null, 0);
                return;
            }
            bar.SetTitle(_glass.Id, _cut.HtmlId(), _table.Pieces.Count, _orderTitle, _orderClient);
            bar.SetCounter(TableTopBar.Counter(_table), _counterOption);
            bar.SetClock(_timer != null ? TableTopBar.ClockSeconds(_timer) : 0, _showClock, IntroState.ClockHidden);
        }

        // D04 · a barra de fases (HTML: o4, chamada a cada troca de etapa, de anel e da rede de chumbo). Só recalcula
        // quando a etapa ou as peças no lugar mudam, porque o anel ativo e a rede percorrem as peças.
        private void UpdatePhases()
        {
            if (!(_phases is IBenchPhases bar)) return;
            if (_table == null || _cutting != null || WindowMoment)
            {
                bar.Show(null);
                _phasesKey = default;
                return;
            }
            var stage = _polish != null ? BenchStage.Polish
                : _solder != null ? BenchStage.Solder
                : _cleaning?.Stage ?? BenchStage.Assemble;
            var key = (stage, TableTopBar.Counter(_table).Placed, _automaticSolder, _polishMode, _table);
            if (key.Equals(_phasesKey)) return;
            _phasesKey = key;
            bar.Show(TablePhases.Of(_table, stage, !_automaticSolder, TablePolish.Applies(_polishMode, false)));
        }

        // D03 · a tela do preparar (HTML: ts monta a camada .t06-prep e y6 a esconde): à vista só no preparar, sem a
        // mesa de corte.
        private void UpdatePrepare()
        {
            if (!(_prepare is IBenchPrepare prep)) return;
            var shown = _table != null && _cutting == null && _cleaning != null &&
                        _cleaning.Stage == BenchStage.Prepare;
            prep.Show(shown, shown && _cleaning.HasTray, shown && _cleaning.ShowsCleanAll);
        }

        // D04 · a barra de dicas da montagem (HTML: gwDicasTick): no montar, até três peças do jogador, com os botões do
        // gamepad depois que ele foi usado e as teclas depois do mouse ou do teclado (HTML: P3, W6). Some com a mesa de
        // corte e no momento de janela, como o resto da interface da mesa.
        private void UpdateHints()
        {
            if (!(_hints is IBenchHints bar)) return;
            UpdateHintsDevice();
            var stage = _polish != null ? BenchStage.Polish
                : _solder != null ? BenchStage.Solder
                : _cleaning?.Stage ?? BenchStage.Assemble;
            var shown = _table != null && _cutting == null && !WindowMoment &&
                        TableHints.Shown(stage, EndSummary != null, TableTopBar.Counter(_table));
            bar.Show(shown ? TableHints.Items(_hintsGamepad, _table.Setup.Rotation) : null, _hintsGamepad);
        }

        // D05 · HTML: ns, na última peça: a lupa desliga (w = false), a seleção limpa (v.selecao.clear()) e o trilho fecha
        // o menu e as sugestões (x2.fechar()). O pano e o filtro desligam no Core (Completed).
        private void EndAssembly()
        {
            if (_input != null)
            {
                _input.MagnifierOn = false;
                _input.ClearSelection();
                _input.CloseSuggestions();
            }
            (_piles as IBenchPiles)?.Show(null);
        }

        /// <summary>H · a opção Símbolos de cor (HTML: acesso.simbolos).</summary>
        public bool ColorSymbolsOn
        {
            get => _colorSymbols;
            set => _colorSymbols = value;
        }

        // H · HTML: simbolos = k (Alt segurado) && opcao("acesso.simbolos") === "ligados"; o _desenharPeca põe o símbolo
        // no ponto de cada vidro solto, na mão um pouco acima.
        private void UpdateSymbols()
        {
            if (!(_symbols is IBenchSymbols view)) return;
            _symbolsShown.Clear();
            var alt = Keyboard.current != null && Keyboard.current.altKey.isPressed;
            if (_colorSymbols && alt && _table != null && _rig != null && _cutting == null)
            {
                var cam = _rig.Model;
                var zoom = cam.Zoom;
                foreach (var p in _table.Pieces.Where(ColorSymbols.Shows).OrderBy(q => q.Z))
                {
                    var at = ColorSymbols.Anchor(p.Position, p.Held, _table.DrawOffset(p, zoom), _table.LiftOf(p));
                    _symbolsShown.Add((cam.WorldToScreen(at), ColorSymbols.For(p.Shape.Family.Value)));
                }
            }
            var scale = _rig != null
                ? GestureLabel.Scale(_rig.Model.WorldToScreen(double2.zero), _rig.Model.WorldToScreen(new double2(100, 0)))
                : 1;
            view.Show(_symbolsShown, (float)scale);
        }

        // D13 · HTML: _desenharCaixaVidros escreve "VIDROS" na tampa enquanto a caixa do corte de estrutura não abriu,
        // com a tampa subindo e sumindo; a mesa de corte por cima a cobre.
        private void UpdateBoxLabel()
        {
            if (!(_boxLabel is IBenchBoxLabel label)) return;
            if (_table == null || _rig == null || _cutting != null || _table.Kind != CutKind.Structure ||
                _table.GlassBoxOpen >= 1)
            {
                label.Show(default, 1, 0);
                return;
            }
            var open = _table.GlassBoxOpen;
            var baseline = GlassBox.LabelBaseline(open);
            var at = _rig.Model.WorldToScreen(baseline);
            var scale = GestureLabel.Scale(at, _rig.Model.WorldToScreen(baseline + new double2(100, 0)));
            label.Show(at, (float)scale, (float)GlassBox.LabelAlpha(open));
        }

        // D05 · HTML: gw103_janela põe a classe gw103-jan no palco por 3,3 s: a interface da mesa fica com opacidade 0 e
        // sem pointer-events. Aqui as telas saem do layout (display: none), o que também tira o ponteiro; a transição de
        // ,6 s fica para o Juice.
        private void UpdateMomentHidden()
        {
            var hide = WindowMoment;
            if (hide == _momentHiding || _momentHidden == null) return;
            _momentHiding = hide;
            foreach (var doc in _momentHidden)
            {
                var root = doc != null ? doc.rootVisualElement : null;
                if (root != null) root.style.display = hide ? DisplayStyle.None : StyleKeyword.Null;
            }
        }

        // D10 · HTML: A5.desenhar, no girar a pílula em (x, y − raio − 26) com o rótulo this.o.rotulo(): "LB · RB" no
        // gamepad (P3), senão "R · botão direito". A pose é a do último quadro da camada da mão (LateUpdate).
        private void UpdateGestureLabel()
        {
            if (!(_gestureLabel is IBenchGestureLabel label)) return;
            var pose = _gestureLayer != null && _gestureLayer.Hand != null ? _gestureLayer.LabelPose : default;
            if (!pose.Label || pose.LabelAlpha <= 0 || _rig == null)
            {
                label.Show(default, 1, 0, _hintsGamepad);
                return;
            }
            var at = _rig.Model.WorldToScreen(pose.LabelAnchor);
            var scale = GestureLabel.Scale(at, _rig.Model.WorldToScreen(pose.LabelAnchor + new double2(100, 0)));
            label.Show(at, (float)scale, (float)pose.LabelAlpha, _hintsGamepad);
        }

        // HTML: W6("mouse") no ponteiro que anda mais de 2 px ou na tecla; W6("pad") no gamepad.
        private void UpdateHintsDevice()
        {
            var pad = Gamepad.current;
            if (_gamepadCursor != null && (_gamepadCursor.MovedThisFrame || _gamepadCursor.PressedThisFrame) ||
                pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame ||
                                pad.buttonNorth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame ||
                                pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame))
                _hintsGamepad = true;
            else if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame ||
                     Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 4 ||
                     pad == null || !pad.enabled)
                _hintsGamepad = false;
        }

        // D03 · HTML: q7, o "Limpar tudo".
        private void OnCleanAllPressed() => _cleaning?.CleanAll();

        // D03 · HTML: y6, o "Montar já": sai do preparar mesmo com peça suja.
        private void OnAssemblePressed()
        {
            if (_cleaning == null || _cleaning.Stage != BenchStage.Prepare) return;
            _cleaning.Assemble(_rig != null ? _rig.Model : null);
        }

        // D11 · HTML: o clique no relógio o esconde ou mostra e salva.
        private void OnClockPressed() => TableTopBar.ToggleClock(IntroState);

        /// <summary>D11 · HTML: mesa.contador; o contador de peças na barra do topo.</summary>
        public bool CounterOption
        {
            get => _counterOption;
            set => _counterOption = value;
        }

        // D11 · HTML: "Voltar à mesa livre" (L.ir("T07", …)). A cena de teste não tem a lista da mesa livre: abre a mesa
        // de novo.
        private void OnEndBack()
        {
            if (EndSummary == null) return;
            Show();
        }

        // D03 · há algo do pano andando: o preparar, um traço, uma limpeza, uma escala ou um brilho a caminho.
        private bool CleaningBusy()
        {
            if (_cleaning.Stage == BenchStage.Prepare || _cleaning.Stroking) return true;
            foreach (var p in _table.Pieces)
                if (p.ClickCleaning != null || p.CleanGlow > 0 || p.DirtFade != null || p.Scale != p.ScaleTarget ||
                    p.Dirt != null && p.Dirt.Active)
                    return true;
            return false;
        }

        /// <summary>
        /// Leva o estado da mesa à superfície: as encaixadas na camada do vidro e as soltas por ordem de empilhar
        /// (HTML: desenhar, peças sem enc ordenadas por z), com as tiras de chumbo e os feltros do corte de estrutura.
        /// O vidro fica no monte dentro da caixa, sob a tampa, até a caixa abrir (HTML: caixaAberta), com o brilho que
        /// corre a rede depois que ela fecha (HTML: redeBrilho), e a peça na mão
        /// passa por cima da tampa (HTML: arrastando).
        /// </summary>
        private void Sync()
        {
            if (_table == null || _surface == null) return;
            _surface.GlassBoxOpen = _table.GlassBoxOpen;
            _surface.NetworkShine = _table.NetworkShine;
            _surface.CompleteTime = _table.CompleteTime;
            foreach (var p in _table.Pieces)
            {
                if (!p.Placed || DirtShown(p) || p.Settle.HasValue) continue;
                if (p.IsLead) _surface.PlaceLead(p.Shape.SourceIndex);
                else _surface.Place(p.Shape.SourceIndex);
            }
            if (_surface.V10Active)
            {
                // D13 · HTML: gw10_chumbo, a primeira vez (ini) já fecha o chumbo das encaixadas.
                _leadGrowth.Advance(_table, 0);
                _surface.SetV10Lead(_table.Pieces.Where(p => !p.IsLead && _leadGrowth.Grown(p))
                    .Select(p => p.Shape.SourceIndex));
            }
            _surface.SetFelts(_table.Felts);
            // HTML: desenhar, _anelFoco calculado uma vez para todas as peças.
            var ring = _table.ActiveRing;
            var zoom = _rig != null ? _rig.Model.Zoom : 1; // D04 · HTML: ftq_desloc, max(,4, cam.z)
            _surface.ActiveRing = ring;
            // D03 · HTML: desenhar, as encaixadas ainda sujas (ou úmidas) ficam fora da camada do vidro e vão antes das
            // soltas, sozinhas no alvo; as ocultas ficam fora da mesa (soltas()); as da bandeja, na escala vista.
            // D04 · HTML: desenhar, as que assentam (settle) também, na pose do assentar.
            var placedDirty = _table.Pieces.Where(p => p.Placed && (DirtShown(p) || p.Settle.HasValue))
                .OrderBy(p => p.IsLead)
                .Select(p =>
                {
                    var pose = _table.SettleOf(p);
                    return new LoosePiece(p.Shape.SourceIndex, pose.Position, pose.Angle, false, p.IsLead, false, 1,
                        p.Dirt, p.CleanGlow, 1, true, p.DirtFade ?? 1, bounce: pose.Scale * _table.PopOf(p));
                });
            _surface.SetLoose(placedDirty.Concat(_table.Pieces.Where(p => !p.Placed && !p.OffTable).OrderBy(p => p.Z)
                .Select(p => new LoosePiece(p.Shape.SourceIndex, p.Position, p.Angle, p.Back, p.IsLead, p.Held,
                    _table.PieceFade(p, ring), p.Dirt, p.CleanGlow, p.Scale, false, 1, _table.LiftOf(p),
                    _table.TiltOf(p), p.Hover, _table.DrawOffset(p, zoom), p.Squash,
                    double.IsNaN(p.Light) ? (double?)null : p.Light, _table.PulseOf(p), _table.Light,
                    _table.PopOf(p))))
                .Concat(LightUps()));
        }

        // D04 · HTML: _desenharFx acende, depois de todas as peças: a arte acesa somada no alvo das que acendem.
        private IEnumerable<LoosePiece> LightUps()
        {
            foreach (var e in _table.Effects)
                if (e.Kind == SnapEffectKind.Light && e.Started && !e.Piece.OffTable)
                    yield return new LoosePiece(e.Piece.Shape.SourceIndex, e.Piece.Target, 0, false, e.Piece.IsLead,
                        placed: true, lightUp: e.LightAlpha);
        }

        // D03 · HTML: suja && (!suja.limpa || suja.ativo), a peça que o desenhar tira das camadas.
        private static bool DirtShown(TablePiece p) => p.Dirt != null && (!p.Dirt.Clean || p.Dirt.Active);
    }
}
