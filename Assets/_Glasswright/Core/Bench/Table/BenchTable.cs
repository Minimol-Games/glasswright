using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cutting;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04 · a mesa de montagem: as peças de um vitral cortado, como chegam (giradas, viradas, espalhadas em volta do
    /// tabuleiro ou num monte) e as regras de mexer nelas (espalhar de novo, girar, virar, encaixar). HTML: C7
    /// (construtor e _inicial, espalhar, girar, virar, tentarEncaixe, podeEncaixar, distEncaixe).
    /// <para>
    /// Movimento por corte até os tweens da Fase 4: a peça já fica no destino e o <see cref="PieceMove"/> ou o
    /// <see cref="PieceSettle"/> guardam o caminho e os tempos do HTML. Ainda não entram os montes e tapetes, os blocos
    /// colados, a sujeira e o restauro parcial (D01, D03, D08).
    /// </para>
    /// </summary>
    public sealed partial class BenchTable
    {
        // HTML: Rc = { tolerante: 36, normal: 22, exato: 10 }; gw10_ativo (desenho da v10 no corte de chumbo) pede 28.
        private const double TolerantSnap = 36, NormalSnap = 22, ExactSnap = 10, LeadlessMinSnap = 28;

        // HTML: _inicial, a saída da caixa: peças partem do meio do monte (p1) com ±60 × ±70 px e duração ,42 s,
        // atraso ,25 s mais até ,8 s pela distância; _espalharColunas anima com ,36 s e atraso até 1,05 s.
        private const double ExitJitterX = 60, ExitJitterY = 70, ExitDuration = .42, ExitDelay = .25, ExitSpread = .8;
        private const double ColumnDuration = .36, ColumnSpread = 1.05;

        private const uint RespreadSalt = 2654435761; // HTML: espalhar, sementeMesa ^ (n·2654435761)
        private const double OnScreenMargin = 20; // HTML: _naTela(x, y, t = 20)
        private const double FeltMargin = 22; // HTML: _feltroSob
        private const double BoundsSlack = 12; // HTML: $5, a caixa da peça mais 12 px do desenho
        private const double NearRadius = 14; // HTML: gw103_pecaPerto, 14 px de tela
        private const double UnstackCell = 6; // HTML: desempilhar, o = 6

        // HTML: _espalharColunas sem casa: zCasa = ,6 e _layout com C2(7); a grade Qc = { C: 10, OX: −800, OY: −480,
        // GW: 360, GH: 216 } e 400 tentativas por peça.
        private const double GridHomeZoom = .6;
        private const uint GridSeed = 7;
        private const double GridCell = 10, GridOriginX = -800, GridOriginY = -480;
        private const int GridWidth = 360, GridHeight = 216, GridTries = 400;
        private const int UnstackRings = 26; // HTML: desempilhar, i = 26
        private const double UnstackDuration = .22; // HTML: mover(a, x, M, .22)
        private const double JoinFactor = .6; // HTML: ftq_unirAoSoltar, achar().filter(x => x.d < tol·.6)
        private const double CascadeStep = .045; // HTML: ftq_cascata, passo
        private const double BreakPush = 10, BreakDuration = .18; // HTML: ftq_desfazerBloco

        // HTML: pa, o ponteiro da peça arrastada fica dentro de x 120–1700 e y 100–1060 da tela.
        private const double DragMinX = 120, DragMaxX = 1700, DragMinY = 100, DragMaxY = 1060;

        private readonly TableSetup _setup;
        private readonly List<TablePiece> _pieces;
        private readonly List<double4> _felts = new List<double4>();
        private readonly bool _leadless;
        private int _respreads;
        private int _gathers;
        private readonly double2[] _designCorners;
        private readonly double _cornerTolerance;
        private readonly Dictionary<TablePiece, bool> _corner = new Dictionary<TablePiece, bool>();
        private double? _opening; // HTML: _abrirCaixa
        private readonly List<TablePiece> _held = new List<TablePiece>();
        private readonly List<double2> _grabOffsets = new List<double2>();
        private int _lastCluster; // HTML: _ftqNG
        private readonly Dictionary<TablePiece, (int rotation, bool back, List<int2> cells)> _masks =
            new Dictionary<TablePiece, (int, bool, List<int2>)>();

        public BenchTable(StainedGlass glass, BenchCut cut, TableSetup setup,
            IReadOnlyCollection<int> fixedPieces = null)
        {
            _setup = setup ?? throw new ArgumentNullException(nameof(setup));
            // D08 · HTML: refModo = mesa.referencia; com o cartão aberto as peças já abrem fora do canto.
            Reference = new TableReference(setup.Reference);
            Piles = new TablePiles(this);
            History = new TableHistory(this);
            if (Reference.WindowOpen) setup.ReferenceWindow = true;
            Kind = cut.Kind;
            var fit = TableBoardFit.For(glass);
            BoardScale = fit.Scale;
            _leadless = glass.OnePiecePerRegion && cut.Kind == CutKind.Lead;
            _pieces = TablePieceShape.For(glass, cut).Select(s => new TablePiece(s, fit.ToTable(s.Center))).ToList();
            GlassBoxOpen = Kind == CutKind.Structure ? 0 : 1;
            if (fixedPieces != null)
                foreach (var i in fixedPieces)
                {
                    var p = _pieces[i];
                    p.Fixed = p.Placed = true;
                }
            var resumed = TryResume(glass, _setup.Saved);
            if (!resumed) Restore(glass);
            _designCorners = DesignCorners(glass.Silhouette);
            _cornerTolerance = math.max(glass.Width, glass.Height) * CornerTolerance;

            if (!resumed) Open(_pieces.Any(p => p.Fixed));
        }

        /// <summary>As opções com que a mesa foi aberta (giros, viradas, encaixe…).</summary>
        public TableSetup Setup => _setup;

        /// <summary>D08 · a referência da mesa: o desenho no tabuleiro, no cartão do canto ou nenhum (HTML: refModo).</summary>
        public TableReference Reference { get; }

        /// <summary>D08 · os montes do trilho (HTML: montes).</summary>
        public TablePiles Piles { get; }

        /// <summary>D11 · o desfazer da mesa (HTML: pilha, lembrar, desfazer).</summary>
        public TableHistory History { get; }

        /// <summary>D08 · o localizador (HTML: loc, localizar).</summary>
        public TableLocator Locator { get; } = new TableLocator();

        /// <summary>
        /// D08 · mostra ou esconde a referência (HTML: b2); com o cartão aberto as peças evitam o canto
        /// (<see cref="TableSetup.ReferenceWindow"/>, HTML: _areasEvitar). False com a opção desligada.
        /// </summary>
        public bool ToggleReference()
        {
            if (!Reference.Toggle()) return false;
            _setup.ReferenceWindow = Reference.WindowOpen;
            return true;
        }

        /// <summary>Uma peça acabou de encaixar (HTML: cb.encaixe).</summary>
        public event Action<TablePiece> Snapped;

        /// <summary>Todas as peças encaixaram (HTML: cb.completo).</summary>
        public event Action Completed;

        /// <summary>A rede de chumbo do corte de estrutura fechou e o brilho começa a correr (HTML: cb.rede).</summary>
        public event Action NetworkClosed;

        /// <summary>A caixa de vidros acabou de abrir e o vidro se espalhou (HTML: cb.caixaAberta).</summary>
        public event Action GlassBoxOpened;

        public CutKind Kind { get; }

        /// <summary>Escala do desenho no tabuleiro (HTML: s).</summary>
        public double BoardScale { get; }

        /// <summary>As peças na ordem da mesa (chumbo antes do vidro).</summary>
        public IReadOnlyList<TablePiece> Pieces => _pieces;

        /// <summary>Zoom de casa, em que as peças espalhadas cabem na tela (HTML: zCasa).</summary>
        public double HomeZoom { get; internal set; } = 1;

        /// <summary>Zoom em que a mesa grande inteira cabe na tela, ou null (HTML: _ftqGrande.zl).</summary>
        public double? BigTableZoom { get; private set; }

        /// <summary>Maior <see cref="TablePiece.Z"/> em uso (HTML: zmax).</summary>
        public int MaxZ { get; private set; }

        /// <summary>Feltros sob as tiras de chumbo do corte de estrutura: x, y, largura, altura (HTML: feltros).</summary>
        public IReadOnlyList<double4> Felts => _felts;

        /// <summary>As peças estão no monte da separação manual (HTML: monteManual).</summary>
        public bool ManualPile { get; private set; }

        /// <summary>As peças saíram da caixa ao abrir a mesa, com movimento (HTML: caixaSaida).</summary>
        public bool ExitedBox { get; private set; }

        /// <summary>Quanto a caixa do vidro do corte de estrutura está aberta, 0–1 (HTML: caixaAberta).</summary>
        public double GlassBoxOpen { get; private set; }

        /// <summary>
        /// O brilho que corre a rede de chumbo depois que ela fecha, 0–1; −1 antes de a rede fechar (HTML: redeBrilho).
        /// </summary>
        public double NetworkShine { get; private set; } = -1;

        /// <summary>Todas as peças encaixadas (HTML: completo).</summary>
        public bool Complete { get; private set; }

        /// <summary>
        /// Segundos desde que a última peça encaixou (HTML: tCompleto), andando com <see cref="AdvanceCompletion"/>; −1
        /// com a mesa incompleta.
        /// </summary>
        public double CompleteTime { get; private set; } = -1;

        /// <summary>O acender da mesa completa, 0–1 (HTML: acesa = o2(tCompleto / ,6)).</summary>
        public double CompletionGlow => TableCompletion.Glow(CompleteTime);

        /// <summary>Folga do encaixe em px da mesa (HTML: distEncaixe).</summary>
        public double SnapDistance
        {
            get
            {
                var d = _setup.Snap switch
                {
                    SnapTolerance.Tolerant => TolerantSnap,
                    SnapTolerance.Exact => ExactSnap,
                    _ => NormalSnap,
                };
                return _leadless ? math.max(d, LeadlessMinSnap) : d;
            }
        }

        /// <summary>A peça na mão do jogador, ou null (HTML: q.pecas[0]).</summary>
        public TablePiece Held { get; private set; }

        /// <summary>As peças na mão: a pega e o resto do bloco dela (HTML: q.pecas).</summary>
        public IReadOnlyList<TablePiece> HeldPieces => _held;

        /// <summary>Peças fora do lugar e à vista (HTML: soltas(), sem as ocultas).</summary>
        public IEnumerable<TablePiece> Loose => _pieces.Where(p => !p.Placed && !p.OffTable);

        /// <summary>A rede de chumbo do corte de estrutura está toda no lugar (HTML: redeCompleta).</summary>
        public bool LeadNetworkComplete => Kind != CutKind.Structure || _pieces.All(p => !p.IsLead || p.Placed);

        /// <summary>
        /// O anel do radial que está sendo montado: o primeiro com peça fora do lugar; −1 fora do radial (HTML:
        /// anelAtivo).
        /// </summary>
        public int ActiveRing
        {
            get
            {
                if (Kind != CutKind.Radial) return -1;
                var rings = _pieces.Max(p => p.Shape.Ring ?? 0) + 1;
                for (var a = 0; a < rings; a++)
                    if (_pieces.Any(p => p.Shape.Ring == a && !p.Placed))
                        return a;
                return rings;
            }
        }

        /// <summary>
        /// D08 · a cor da peça para os montes: o hex, a etiqueta e se é de duas cores (HTML: l6). Vem da forma da peça;
        /// os testes trocam pela do HTML (<see cref="ColorOverride"/>) para conferir as regras sem a aproximação do
        /// raster das regiões no clássico e no radial.
        /// </summary>
        internal (string hex, string tag, bool mixed) ColorOf(TablePiece piece) =>
            ColorOverride?.Invoke(piece) ?? (piece.Shape.Color, piece.Shape.Tag, piece.Shape.Mixed);

        /// <summary>Para os testes: a cor de cada peça como o HTML a vê (l6).</summary>
        internal System.Func<TablePiece, (string hex, string tag, bool mixed)?> ColorOverride { get; set; }

        /// <summary>D08 · quantos anéis o radial tem; 0 fora do radial (HTML: nAneis, info.aneis.length).</summary>
        public int RingCount => Kind != CutKind.Radial ? 0 : _pieces.Max(p => p.Shape.Ring ?? 0) + 1;

        /// <summary>
        /// D08 · vidro da Estrutura ainda na caixa: fora do lugar, antes de a rede de chumbo fechar e a caixa abrir
        /// (HTML: esmaecida).
        /// </summary>
        public bool Boxed(TablePiece piece) => Kind == CutKind.Structure && !piece.IsLead && !piece.Placed &&
                                               !(LeadNetworkComplete && GlassBoxOpen >= 1);

        /// <summary>Alfa das peças dos anéis fora do foco no radial (HTML: _desenharPeca, b = ,32).</summary>
        public const double UnfocusedRingFade = .32;

        /// <summary>Alfa máximo do vidro do corte de estrutura antes de a caixa abrir (HTML: esmaecida, b ≤ ,45).</summary>
        public const double BoxedGlassFade = .45;

        /// <summary>
        /// O alfa com que a peça é desenhada (HTML: _desenharPeca, b): 1 encaixada; ,32 no radial com foco
        /// (<see cref="TableSetup.RadialFocus"/>) se o anel vem depois do ativo; no máximo ,45 no vidro do corte de
        /// estrutura enquanto a rede não fecha e a caixa não abre (esmaecida). Os filtros da bancada (borda, cantos,
        /// chumbo) põem ,25 (,2 nos cantos) nas peças fora deles (D08).
        /// </summary>
        public double PieceFade(TablePiece piece) =>
            PieceFade(piece, Kind == CutKind.Radial && _setup.RadialFocus ? ActiveRing : -1);

        /// <summary>
        /// <see cref="PieceFade(TablePiece)"/> com o anel ativo já calculado (<see cref="ActiveRing"/>), para várias
        /// peças no mesmo quadro (HTML: _anelFoco, calculado uma vez por desenhar).
        /// </summary>
        public double PieceFade(TablePiece piece, int activeRing)
        {
            if (piece.Placed) return 1;
            var b = 1.0;
            if (Kind == CutKind.Radial && _setup.RadialFocus && (piece.Shape.Ring ?? 0) > activeRing)
                b = UnfocusedRingFade;
            // D08 · HTML: o filtro troca o alfa (não multiplica): ,25 na borda e no chumbo, ,2 nos cantos.
            if (Filter == TableFilter.Border && !piece.Shape.Border) b = FilteredFade;
            if (Filter == TableFilter.Corners && !IsCorner(piece)) b = FilteredCornerFade;
            if (Filter == TableFilter.Lead && !piece.Shape.HeavyLead) b = FilteredFade;
            if (Kind == CutKind.Structure && !piece.IsLead && !(LeadNetworkComplete && GlassBoxOpen >= 1))
                b = math.min(b, BoxedGlassFade);
            return b;
        }

        // D08 · HTML: _desenharPeca, b com o filtro; ar, a tolerância do canto (max(W, H)·,012); Oc, quina < 135°.
        private const double FilteredFade = .25, FilteredCornerFade = .2, CornerTolerance = .012, CornerAngle = 135;
        private const double GatherRadius = .28, GatherStretch = 1.3, GatherDuration = .38;
        private const uint GatherSalt = 40503;
        private const double SpreadHereGap = 16, SpreadHereDuration = .32, SpreadHereDelay = .012; // a semente do juntar (o HTML usa Date.now)

        /// <summary>D08 · o filtro "Ver só" (HTML: filtro); as peças soltas fora dele ficam esmaecidas e travadas.</summary>
        public TableFilter Filter { get; private set; }

        /// <summary>
        /// D08 · liga o filtro, ou desliga se já é ele (HTML: T, as teclas B e K e o "Mostrar todas").
        /// </summary>
        public void ToggleFilter(TableFilter filter) => Filter = Filter == filter ? TableFilter.None : filter;

        /// <summary>
        /// D08 · o botão da borda: sem filtro → borda → cantos → sem filtro (HTML: gw103_cicloBorda).
        /// </summary>
        public void CycleBorderFilter() => Filter = Filter == TableFilter.Border ? TableFilter.Corners
            : Filter == TableFilter.Corners ? TableFilter.None : TableFilter.Border;

        /// <summary>
        /// D08 · a peça solta está fora do filtro: não se pega nem se junta (HTML: travada).
        /// </summary>
        public bool IsLocked(TablePiece piece) => !piece.Placed &&
            (Filter == TableFilter.Border && !piece.Shape.Border || Filter == TableFilter.Corners && !IsCorner(piece) ||
             Filter == TableFilter.Lead && !piece.Shape.HeavyLead);

        /// <summary>
        /// D08 · peça de vidro da borda com um vértice a menos de max(W, H)·,012 de um canto do desenho (HTML: ar).
        /// </summary>
        public bool IsCorner(TablePiece piece)
        {
            if (_corner.TryGetValue(piece, out var cached)) return cached;
            var corner = false;
            if (piece.Shape.Border && !piece.IsLead)
                foreach (var c in _designCorners)
                foreach (var path in piece.Shape.Paths)
                foreach (var v in path)
                    if (math.abs(v.x - c.x) < _cornerTolerance && math.abs(v.y - c.y) < _cornerTolerance)
                        corner = true;
            _corner[piece] = corner;
            return corner;
        }

        // HTML: Oc, os vértices da silhueta com ângulo interno menor que 135°.
        private static double2[] DesignCorners(double2[] silhouette)
        {
            var corners = new List<double2>();
            var o = silhouette.Length;
            for (var r = 0; r < o; r++)
            {
                double2 prev = silhouette[(r - 1 + o) % o], at = silhouette[r], next = silhouette[(r + 1) % o];
                double2 c = prev - at, l = next - at;
                double d = math.length(c), m = math.length(l);
                if (d == 0 || m == 0) continue;
                var angle = math.acos(math.clamp(math.dot(c, l) / (d * m), -1, 1)) * 180 / math.PI_DBL;
                if (angle < CornerAngle) corners.Add(at);
            }
            return corners.ToArray();
        }

        /// <summary>
        /// D08 · junta as peças soltas que não estão travadas nem num bloco num monte na maior faixa livre da esquerda
        /// (ou na maior de todas) com a câmera como vai ficar: raio de ,28 do menor lado, ±r em x e ±1,3·r em y, em ,38 s,
        /// empilhadas em ordem sorteada (HTML: juntar → juntarEm). O sorteio usa a semente da mesa e a vez do juntar.
        /// </summary>
        public void Gather(TableCamera camera)
        {
            var pieces = _pieces.Where(p => !p.Placed && !p.OffTable && !p.InCleaningTray && !p.Held && !IsLocked(p) &&
                                            p.Cluster == null && Piles.MatOf(p) == null).ToList();
            if (pieces.Count == 0) return;
            History.Remember(pieces, TableHistory.Gather);
            var zones = CameraZones(camera);
            double Area(ScatterZone z) => z.Rect.z * z.Rect.w;
            var left = zones.Where(z => z.Side < 0).OrderByDescending(Area).ToList();
            var zone = left.Count > 0 ? left[0] : zones.OrderByDescending(Area).First();
            var r = zone.Rect;
            var center = new double2(r.x + r.z / 2, r.y + r.w / 2);
            var radius = math.min(r.z, r.w) * GatherRadius;
            _gathers++;
            var rnd = new CutRandom(_setup.Seed ^ unchecked((uint)_gathers * GatherSalt));
            foreach (var p in pieces)
                Move(p, center + new double2(rnd.Between(-radius, radius),
                    rnd.Between(-radius * GatherStretch, radius * GatherStretch)), GatherDuration, 0);
            foreach (var p in rnd.Shuffle(pieces.ToList())) p.Z = ++MaxZ;
        }

        /// <summary>
        /// D08 · "Juntar aqui": as peças num monte em volta de <paramref name="center"/>, ±r em x e ±1,3·r em y, em
        /// ordem sorteada (HTML: juntarEm). O sorteio usa a semente da mesa e a vez do juntar.
        /// </summary>
        public void GatherAt(IReadOnlyList<TablePiece> pieces, double2 center, double radius)
        {
            _gathers++;
            var rnd = new CutRandom(_setup.Seed ^ unchecked((uint)_gathers * GatherSalt));
            foreach (var p in pieces)
                Move(p, center + new double2(rnd.Between(-radius, radius),
                    rnd.Between(-radius * GatherStretch, radius * GatherStretch)), GatherDuration, 0);
            foreach (var p in rnd.Shuffle(pieces.ToList())) p.Z = ++MaxZ;
        }

        /// <summary>
        /// D08 · "Espalhar aqui": as peças em grade em volta de <paramref name="center"/>, round(√(n·1,2)) colunas e
        /// células do maior lado + 16 px, cada uma centrada na sua; se a grade cai sobre o tabuleiro, sai pelo lado mais
        /// perto com 12 px de folga; ,32 s com ,012 s de atraso por peça (HTML: espalharEm, tr = 16).
        /// </summary>
        public void SpreadAt(IReadOnlyList<TablePiece> pieces, double2 center)
        {
            if (pieces.Count == 0) return;
            var boxes = pieces.Select(p => TableScatter.PieceBox(p, BoardScale, double2.zero)).ToList();
            var r = boxes.Max(b => math.max(b.z, b.w)) + SpreadHereGap;
            var cols = math.max(1, JsRound(math.sqrt(pieces.Count * 1.2)));
            var rows = (pieces.Count + cols - 1) / cols;
            var x0 = center.x - cols * r / 2;
            var y0 = center.y - rows * r / 2;
            double w = cols * r, h = rows * r;
            var j = TableLayout.Board;
            if (x0 < j.x + j.z && x0 + w > j.x && y0 < j.y + j.w && y0 + h > j.y)
            {
                double left = x0 + w - j.x + 12, right = j.x + j.z - x0 + 12;
                if (left < right) x0 -= left;
                else x0 += right;
            }

            for (var k = 0; k < pieces.Count; k++)
            {
                var b = boxes[k];
                Move(pieces[k], new double2(x0 + k % cols * r + r / 2 - b.x - b.z / 2,
                    y0 + k / cols * r + r / 2 - b.y - b.w / 2), SpreadHereDuration, k * SpreadHereDelay);
                pieces[k].Z = ++MaxZ;
            }
        }

        /// <summary>
        /// Espalha de novo as peças soltas em volta do tabuleiro, com outra arrumação a cada vez (HTML: espalhar).
        /// Centraliza a câmera se alguma peça ficar fora da tela.
        /// </summary>
        public void Respread(TableCamera camera)
        {
            var loose = Loose.Where(p => Piles.MatOf(p) == null).ToList(); // HTML: espalhar, !tapeteDe(t)
            // HTML: espalhar, lembrar(pecas sem enc, sem bandeja e fora dos tapetes).
            History.Remember(_pieces.Where(p => !p.Placed && p.Pile == null && Piles.MatOf(p) == null), TableHistory.Spread);
            if (Kind == CutKind.Structure && GlassBoxOpen < 1) loose = loose.Where(p => p.IsLead).ToList();
            ManualPile = false;
            _respreads++;
            var seed = _setup.Seed ^ unchecked((uint)((ulong)_respreads * RespreadSalt));
            SpreadColumns(new CutRandom(seed).Shuffle(loose), true);
            camera.HomeZoom = HomeZoom;
            camera.BigTableZoom = BigTableZoom;
            if (!loose.All(p => OnScreen(camera, p.Position))) camera.Center(false);
        }

        /// <summary>
        /// Avança <paramref name="dt"/> segundos o brilho da rede e a abertura da caixa (HTML: o passo da mesa): o
        /// brilho anda 1/1,5 por segundo; quando chega a 1, a caixa começa a abrir no mesmo passo e leva ,6 s; aberta, o
        /// vidro se espalha (<see cref="Respread"/>) e <see cref="GlassBoxOpened"/> avisa.
        /// </summary>
        public void AdvanceGlassBox(double dt, TableCamera camera)
        {
            if (NetworkShine >= 0 && NetworkShine < 1)
            {
                NetworkShine = math.min(1, NetworkShine + dt / GlassBox.ShineDuration);
                if (NetworkShine >= 1) _opening = 0;
            }
            if (_opening == null) return;
            _opening += dt;
            GlassBoxOpen = math.saturate(_opening.Value / GlassBox.OpenDuration);
            if (GlassBoxOpen < 1) return;
            _opening = null;
            Respread(camera);
            GlassBoxOpened?.Invoke();
        }

        /// <summary>O passo da mesa completa: o relógio tCompleto anda <paramref name="dt"/> s (HTML: tCompleto += dt).</summary>
        public void AdvanceCompletion(double dt)
        {
            if (Complete) CompleteTime += dt;
        }

        /// <summary>Abre a caixa do vidro do corte de estrutura e espalha as peças (HTML: caixaAberta ≥ 1 → espalhar).</summary>
        public void OpenGlassBox(TableCamera camera)
        {
            if (GlassBoxOpen >= 1) return;
            GlassBoxOpen = 1;
            Respread(camera);
        }

        /// <summary>D10 · uma peça vai girar pelo <see cref="Rotate"/> (HTML: o v.girar embrulhado pelo n0("girar")).</summary>
        public event System.Action<TablePiece> Rotated;

        /// <summary>
        /// Gira a peça um quarto de volta no sentido horário (HTML: girar); num bloco, o bloco inteiro gira em volta
        /// dela e, na mão, continua preso ao ponteiro do mesmo jeito (HTML: ftq_girarBloco).
        /// </summary>
        public void Rotate(TablePiece piece)
        {
            if (piece == null || piece.Placed) return;
            Rotated?.Invoke(piece);
            if (piece.Cluster == null)
            {
                Turn(piece);
                return;
            }

            var held = _held.IndexOf(piece);
            foreach (var m in Members(piece))
            {
                Turn(m);
                if (m == piece) continue;
                var d = m.Position - piece.Position;
                m.Position = piece.Position + new double2(-d.y, d.x);
                var k = held >= 0 ? _held.IndexOf(m) : -1;
                if (k < 0) continue;
                var o = _grabOffsets[k] - _grabOffsets[held];
                _grabOffsets[k] = _grabOffsets[held] + new double2(-o.y, o.x);
            }
        }

        private static void Turn(TablePiece piece)
        {
            piece.Rotation = (piece.Rotation + 1) % 4;
            piece.Angle += math.PI_DBL / 2; // HTML: girarPara = (girarPara ?? ang) + π/2, alcançado por corte
        }

        /// <summary>Vira a peça de vidro (HTML: virar); tiras de chumbo não viram.</summary>
        public void Flip(TablePiece piece)
        {
            if (piece == null || piece.Placed || piece.IsLead) return;
            piece.Back = !piece.Back;
        }

        /// <summary>Põe a peça por cima das outras (HTML: z = ++zmax).</summary>
        public void BringToFront(TablePiece piece) => piece.Z = ++MaxZ;

        /// <summary>
        /// D03 · leva a peça solta a <paramref name="to"/> em <paramref name="duration"/> s depois de
        /// <paramref name="delay"/> s (HTML: mover). Sem tweens até a Fase 4: chega por corte (<see cref="PieceMove"/>).
        /// </summary>
        public void Slide(TablePiece piece, double2 to, double duration = PieceMove.DefaultDuration, double delay = 0) =>
            Move(piece, to, duration, delay);

        /// <summary>D03 · quanto a escala da peça anda por segundo para o alvo (HTML: min(1, dt · 9)).</summary>
        public const double ScaleRate = 9;

        /// <summary>D03 · diferença em que a escala chega ao alvo (HTML: |escalaVis − alvo| &lt; ,005).</summary>
        public const double ScaleSnap = .005;

        /// <summary>D04 · tempo para a peça pega subir inteira (HTML: liftT += dt / ,09).</summary>
        public const double LiftDuration = .09;

        /// <summary>D04 · a velocidade em x (px/s) que dá a inclinação máxima (HTML: v / 900).</summary>
        public const double TiltSpeed = 900;

        /// <summary>D04 · a inclinação máxima, 2° (HTML: ,0349 rad).</summary>
        public const double MaxTilt = .0349;

        /// <summary>D04 · velocidade com que a inclinação segue o alvo (HTML: min(1, dt · 12)).</summary>
        public const double TiltRate = 12;

        /// <summary>
        /// D04 · a curva da subida, que passa um pouco do alvo e volta (HTML: ftxA_back: x = clamp(t) − 1,
        /// 1 + 2,05x³ + 1,05x²).
        /// </summary>
        public static double LiftEase(double t)
        {
            var x = math.clamp(t, 0, 1) - 1;
            return 1 + 2.05 * x * x * x + 1.05 * x * x;
        }

        /// <summary>
        /// D04 · quanto a peça está erguida no desenho: 0 fora da mão, 1 com movimento reduzido, e a curva do tempo de
        /// subida (HTML: ftxK = s ? movReduzido ? 1 : ftxA_back(liftT) : 0).
        /// </summary>
        public double LiftOf(TablePiece piece) =>
            !piece.Held ? 0 : _setup.ReducedMotion ? 1 : LiftEase(piece.LiftTime);

        /// <summary>D04 · a inclinação no desenho: só na mão e sem movimento reduzido (HTML: ftxTl).</summary>
        public double TiltOf(TablePiece piece) => piece.Held && !_setup.ReducedMotion ? piece.Tilt : 0;

        /// <summary>
        /// D04 · avança <paramref name="dt"/> s a subida e a inclinação das peças na mão; a que saiu da mão volta ao
        /// chão (HTML: atualizar, o ramo de arrastando). Devolve se alguma peça mudou (para redesenhar).
        /// </summary>
        public bool AdvanceLift(double dt)
        {
            var changed = false;
            foreach (var p in _pieces)
            {
                if (p.Held)
                {
                    p.LiftTime = math.min(1, p.LiftTime + dt / LiftDuration);
                    var v = p.LastX == null ? 0 : (p.Position.x - p.LastX.Value) / math.max(dt, .001);
                    var target = _setup.ReducedMotion ? 0 : math.clamp(v / TiltSpeed, -1, 1) * MaxTilt;
                    p.Tilt += (target - p.Tilt) * math.min(1, dt * TiltRate);
                    p.LastX = p.Position.x;
                    // HTML: ftq_desloc com s: o aperto ,04 · (1 − t / ,06) e o puxão para o alvo, se a peça pode encaixar
                    // ali (de frente, sem giro, perto); o 1.º quadro segue com ,2.
                    p.HeldTime += dt;
                    var k = p.HeldTime / SquashDuration;
                    p.Squash = _setup.ReducedMotion || k >= 1 ? 0 : MaxSquash * (1 - k);
                    var near = p.Rotation % 4 == 0 && !p.Back && CanPlace(p) && IsNear(p);
                    var rate = p.PullStarted ? math.min(1, dt / PullTime + PullFloor) : PullFloor;
                    p.Pull += ((near ? 1 : 0) - p.Pull) * rate;
                    p.PullStarted = true;
                    changed = true;
                }
                else if (p.LiftTime != 0 || p.Pull != 0 || p.Squash != 0)
                {
                    p.LiftTime = 0;
                    p.Tilt = 0;
                    p.LastX = null;
                    p.Squash = 0;
                    p.Pull = 0;
                    changed = true;
                }
            }
            return changed;
        }

        private const double PieceLightTime = .06; // HTML: min(1, dt / ,06)
        private const double PieceLightMaxDt = .1; // HTML: min(,1, tt2 − _lzT)
        private const double PieceLightSnap = .01;
        private const double PulseFrom = .6; // HTML: ant < ,6 && luzT ≥ ,6
        private const double PulseLength = .18; // HTML: (t − _ftqAcende) / ,18

        /// <summary>
        /// D04 · avança <paramref name="dt"/> s a luz de cada peça de vidro: o alvo é 1 no lugar ou dentro do tabuleiro
        /// e ,4 fora; começa no alvo e o segue em ,06 s (dt até ,1 s), indo direto a ele a menos de ,01; ao passar de
        /// ,6 subindo, sem movimento reduzido, começa o pulso (HTML: ftq_imgPeca). Devolve se algo mudou.
        /// </summary>
        public bool AdvancePieceLight(double dt)
        {
            var changed = false;
            var step = math.min(1, math.clamp(dt, 0, PieceLightMaxDt) / PieceLightTime);
            foreach (var p in _pieces)
            {
                if (p.IsLead) continue;
                if (p.PulseAge is double age)
                {
                    p.PulseAge = age + dt >= PulseLength ? (double?)null : age + dt;
                    changed = true;
                }
                var target = p.Placed || LoosePieceDraws.OnBoard(p.Position) ? 1 : LoosePieceDraws.LitFloor;
                if (double.IsNaN(p.Light))
                {
                    p.Light = target;
                    changed = true;
                    continue;
                }
                if (p.Light == target) continue;
                var before = p.Light;
                var light = before + (target - before) * step;
                if (math.abs(target - light) < PieceLightSnap) light = target;
                if (light > before + .005 && before < PulseFrom && light >= PulseFrom && !_setup.ReducedMotion)
                    p.PulseAge = 0;
                p.Light = light;
                changed = true;
            }
            return changed;
        }

        /// <summary>D04 · o pulso de quando a peça acende, de 0 a 1 e de volta em ,18 s (HTML: sin(π · ac2)).</summary>
        public double PulseOf(TablePiece piece) =>
            piece.PulseAge is double age ? math.sin(math.PI * age / PulseLength) : 0;

        /// <summary>D04 · o aperto da peça recém-pega (HTML: _ftqSq = ,04 · (1 − k)).</summary>
        public const double MaxSquash = .04;

        /// <summary>D04 · quanto dura o aperto (HTML: k = (t − _ftqPega) / ,06).</summary>
        public const double SquashDuration = .06;

        /// <summary>D04 · quanto do caminho até o alvo o puxão leva (HTML: (tx − d) · ,18 · _ftqPux).</summary>
        public const double PullShare = .18;

        private const double PullTime = .08; // HTML: min(1, dt / ,08 + ,2)
        private const double PullFloor = .2;

        /// <summary>D04 · quanto a peça sob o ponteiro sobe, em px de tela (HTML: 2 · pairaT / max(,4, z)).</summary>
        public const double HoverRise = 2;

        /// <summary>D04 · o tempo do pairar subir ou descer (HTML: k = min(1, dt / ,09)).</summary>
        public const double HoverTime = .09;

        private const double HoverQuiet = .12; // HTML: tt2 − _ftqArrT > ,12
        private const double HoverSample = .05; // HTML: tt2 − _hT > ,05
        private const double HoverZero = .005;
        private double _hoverClock;
        private double _sinceHeld = 9;
        private double _hoverSampledAt = -9;
        private double2? _hoverPointer;
        private TablePiece _hoverPiece;

        /// <summary>
        /// D04 · avança <paramref name="dt"/> s o pairar: no montar, sem peça na mão há mais de ,12 s, a peça solta sob
        /// <paramref name="pointer"/> (px de tela; lido de novo só a cada ,05 s e se mexeu) sobe e as outras descem,
        /// em ,09 s; peça em bloco ou esmaecida não paira (HTML: o Ftq.porQuadro do pairaT). Devolve se algo mudou.
        /// </summary>
        public bool AdvanceHover(double dt, double2? pointer, TableCamera camera, bool assembling)
        {
            _hoverClock += dt;
            _sinceHeld = Held != null ? 0 : _sinceHeld + dt;
            TablePiece target = null;
            if (pointer is double2 at && assembling && _sinceHeld > HoverQuiet)
            {
                var moved = !_hoverPointer.HasValue || math.any(_hoverPointer.Value != at);
                if (moved && _hoverClock - _hoverSampledAt > HoverSample)
                {
                    _hoverPointer = at;
                    _hoverSampledAt = _hoverClock;
                    _hoverPiece = PieceAt(camera.ScreenToWorld(at));
                }
                target = _hoverPiece;
            }
            else
                _hoverPiece = null;
            if (target != null && (target.Cluster != null || PieceFade(target) < 1)) target = null;

            var k = math.min(1, dt / HoverTime);
            var changed = false;
            foreach (var p in _pieces)
            {
                if (p != target && p.Hover == 0) continue;
                var h = p.Hover + ((p == target ? 1 : 0) - p.Hover) * k;
                if (h < HoverZero && p != target) h = 0;
                changed |= h != p.Hover;
                p.Hover = h;
            }
            return changed;
        }

        /// <summary>
        /// D04 · o deslocamento do desenho de <paramref name="piece"/> com zoom <paramref name="zoom"/>: na mão, o
        /// puxão para o alvo; solta, o pairar sobe 2 px de tela; nada com movimento reduzido (HTML: ftq_desloc).
        /// </summary>
        public double2 DrawOffset(TablePiece piece, double zoom)
        {
            if (_setup.ReducedMotion) return double2.zero;
            if (piece.Held) return piece.Pull > .01 ? (piece.Target - piece.Position) * PullShare * piece.Pull : double2.zero;
            if (piece.Hover > .001 && !piece.Placed) return new double2(0, -HoverRise * piece.Hover / math.max(.4, zoom));
            return double2.zero;
        }

        /// <summary>D13 · a fração das peças no lugar, com as fixas (HTML: progresso).</summary>
        public double Progress
        {
            get
            {
                var placed = 0;
                foreach (var p in _pieces)
                    if (p.Placed) placed++;
                return _pieces.Count == 0 ? 0 : (double)placed / _pieces.Count;
            }
        }

        /// <summary>
        /// D13 · quanto a mesa de luz já acendeu, de 0 a 1: começa apagada, segue o progresso e acende inteira na
        /// última peça (HTML: luzMesa).
        /// </summary>
        public double Light { get; private set; }

        /// <summary>Velocidade com que a luz segue o progresso (HTML: 1 − exp(−dt · 5)).</summary>
        public const double LightRate = 5;

        /// <summary>A luz a menos disto do progresso encosta nele (HTML: |r − luzMesa| &lt; ,002).</summary>
        public const double LightSnap = .002;

        /// <summary>
        /// D13 · avança <paramref name="dt"/> s a luz da mesa rumo ao progresso (HTML: atualizar, luzMesa += (r −
        /// luzMesa) · (1 − exp(−dt · 5)), direto com movimento reduzido).
        /// </summary>
        public void AdvanceLight(double dt)
        {
            var r = Progress;
            Light = _setup.ReducedMotion ? r : Light + (r - Light) * (1 - math.exp(-dt * LightRate));
            if (math.abs(r - Light) < LightSnap) Light = r;
        }

        /// <summary>
        /// D03 · avança <paramref name="dt"/> s a escala das peças rumo ao alvo (HTML: atualizar, escalaVis += (alvo −
        /// escalaVis) · min(1, dt · 9), direto com movimento reduzido).
        /// </summary>
        public void AdvanceScales(double dt)
        {
            foreach (var p in _pieces)
            {
                var target = p.ScaleTarget;
                if (p.Scale == target) continue;
                p.Scale = _setup.ReducedMotion ? target : p.Scale + (target - p.Scale) * math.min(1, dt * ScaleRate);
                if (math.abs(p.Scale - target) < ScaleSnap) p.Scale = target;
            }
        }

        /// <summary>
        /// D03 · arruma em volta do tabuleiro as peças que saíram da bandeja de limpeza, na grade livre da casa (HTML:
        /// y6, _layout(D, C2(semente ^ 99), zonas da casa, 1, true)).
        /// </summary>
        public void LayoutFromTray(IList<TablePiece> pieces)
        {
            Layout(pieces, new CutRandom(_setup.PieceSeed ^ TraySalt), TableScatter.WorldZones(HomeZoom, _setup,
                Kind == CutKind.Structure && GlassBoxOpen < 1, ManualPile, Piles.MatRects), true);
        }

        private const uint TraySalt = 99; // HTML: C2(n ^ 99)

        /// <summary>
        /// D02 · depois da mesa de corte, arruma as peças de vidro soltas em montes por cor nas laterais da mesa, cada
        /// cor na sua faixa da tela (<see cref="CutPiles"/>), com a grade livre (HTML: gw10_montes → _layout(peças da
        /// cor, C2(semente), [faixa], 1, true)). A família vem da peça do corte.
        /// </summary>
        public void LayoutCutPiles(TableCamera camera, IReadOnlyList<BenchPiece> cutPieces)
        {
            // HTML: tipo "vidro", sem enc, fora da bandeja, não oculta e não suja.
            var loose = _pieces.Where(p => !p.IsLead && !p.Placed && !p.InCleaningTray && !p.OffTable && !p.Dirty)
                .ToList();
            if (loose.Count == 0) return;
            ColorFamily FamilyOf(TablePiece p) => cutPieces[p.Shape.SourceIndex].Traits.Family;
            var areas = SheetOptions.FamilyOrder.Where(f => loose.Any(p => FamilyOf(p) == f))
                .Select(f => (f, loose.Where(p => FamilyOf(p) == f).Sum(p => p.Shape.Area))).ToList();
            foreach (var pile in CutPiles.Arrange(areas))
            {
                var r = pile.Rect;
                var a = camera.ScreenToWorld(new double2(r.x, r.y));
                var b = camera.ScreenToWorld(new double2(r.z, r.w));
                var zone = new ScatterZone(new double4(a.x, a.y, b.x - a.x, b.y - a.y), 0);
                Layout(loose.Where(p => FamilyOf(p) == pile.Family).ToList(), new CutRandom(pile.Seed), new[] { zone },
                    true);
            }
        }

        /// <summary>Leva a peça solta a <paramref name="position"/> (arrastar).</summary>
        public void MoveTo(TablePiece piece, double2 position)
        {
            if (piece.Placed) return;
            piece.Move = null;
            piece.Position = position;
        }

        /// <summary>
        /// A peça já pode encaixar: no estrutura, o vidro só depois da rede de chumbo e da caixa aberta; no radial, um
        /// anel só depois do anterior inteiro (HTML: podeEncaixar).
        /// </summary>
        public bool CanPlace(TablePiece piece)
        {
            if (Kind == CutKind.Structure && !piece.IsLead) return LeadNetworkComplete && GlassBoxOpen >= 1;
            if (Kind == CutKind.Radial && piece.Shape.Ring is int ring && ring > 0)
                return _pieces.All(p => p.Shape.Ring != ring - 1 || p.Placed);
            return true;
        }

        /// <summary>O centro da peça está a menos de <see cref="SnapDistance"/>·<paramref name="factor"/> do alvo (HTML: perto).</summary>
        public bool IsNear(TablePiece piece, double factor = 1) =>
            math.distance(piece.Position, piece.Target) < SnapDistance * factor;

        /// <summary>
        /// Encaixa a peça se ela estiver de frente, sem giro, perto do alvo e já puder encaixar (HTML: tentarEncaixe).
        /// A peça vai ao alvo e assenta (<see cref="TablePiece.Settle"/>).
        /// </summary>
        public bool TrySnap(TablePiece piece)
        {
            if (piece.Placed || piece.Rotation % 4 != 0 || piece.Back || !CanPlace(piece) || !IsNear(piece))
                return false;
            Place(piece, new PieceSettle(piece.Position, piece.Angle, _setup.ReducedMotion), -.08, .6);
            // D08 · HTML: tentarEncaixe, a peça localizada que encaixa apaga o localizador.
            if (Locator.Piece == piece) Locator.Clear();
            Cascade(piece);
            return true;
        }

        private void Place(TablePiece piece, PieceSettle settle, double snapTime = 0, double snapDuration = .7)
        {
            // D04 · HTML: tentarEncaixe (t = −,08, dur ,6) e colocarDireto (t = 0, dur ,7), fx encaixe.
            _effects.Add(new SnapEffect(SnapEffectKind.Snap, piece, snapTime, snapDuration));
            piece.Settle = settle;
            piece.SettleTime = -settle.Delay; // HTML: ftq_cascata, settle.t = −atraso
            piece.SettleContact = false;
            piece.Placed = true;
            piece.Move = null;
            piece.Position = piece.Target;
            piece.Angle = 0; // HTML: a encaixada é desenhada com ângulo 0 depois de assentar
            Snapped?.Invoke(piece);
            // HTML: _checarMarcos, a última tira da rede começa o brilho.
            if (Kind == CutKind.Structure && piece.IsLead && LeadNetworkComplete && NetworkShine < 0)
            {
                NetworkShine = 0;
                NetworkClosed?.Invoke();
            }
            if (!Complete && _pieces.All(p => p.Placed))
            {
                Complete = true;
                CompleteTime = 0;
                // D05 · HTML: ns, v.filtro = null; gw103_janela, v.luzMesa = 1.
                Filter = TableFilter.None;
                Light = 1;
                Completed?.Invoke();
            }
        }

        /// <summary>
        /// A peça de um bloco encaixou: o resto do bloco vai direto ao lugar, do alvo mais perto ao mais longe, cada
        /// um ,045 s depois do anterior (HTML: ftq_cascata, colocarDireto). O bloco acaba; quem ainda não pode
        /// encaixar fica solto.
        /// </summary>
        private void Cascade(TablePiece piece)
        {
            if (piece.Cluster is not int cluster) return;
            var others = _pieces.Where(q => q != piece && q.Cluster == cluster && !q.Placed)
                .OrderBy(q => Polygons.Hypot(q.Target.x - piece.Target.x, q.Target.y - piece.Target.y)).ToList();
            piece.Cluster = null;
            var step = _setup.ReducedMotion ? 0 : CascadeStep;
            for (var k = 0; k < others.Count; k++)
            {
                var q = others[k];
                q.Cluster = null;
                if (!CanPlace(q)) continue;
                // HTML: colocarDireto: de frente, sem giro, ângulo na volta inteira mais perto.
                q.Rotation = 0;
                q.Back = false;
                q.Angle = math.floor(q.Angle / (2 * math.PI_DBL) + .5) * (2 * math.PI_DBL);
                Place(q, new PieceSettle(q.Position, q.Angle, _setup.ReducedMotion, (k + 1) * step));
            }
        }

        /// <summary>
        /// Põe a peça direto no lugar, de frente, sem giro e com o ângulo na volta inteira mais perto, assentando como
        /// num encaixe; a última fecha a janela (HTML: colocarDireto, usado pela revisão e pelo bloco).
        /// </summary>
        public void PlaceDirect(TablePiece piece)
        {
            if (piece == null || piece.Placed || piece.Held) return;
            piece.Rotation = 0;
            piece.Back = false;
            piece.Angle = math.floor(piece.Angle / (2 * math.PI_DBL) + .5) * (2 * math.PI_DBL);
            Place(piece, new PieceSettle(piece.Position, piece.Angle, _setup.ReducedMotion, 0));
        }

        /// <summary>As peças soltas do bloco da peça, ou só ela (HTML: ftq_membros).</summary>
        public IReadOnlyList<TablePiece> Members(TablePiece piece)
        {
            if (piece == null) return Array.Empty<TablePiece>();
            if (piece.Cluster is not int cluster) return new[] { piece };
            return _pieces.Where(q => q.Cluster == cluster && !q.Placed).ToList();
        }

        /// <summary>
        /// Desfaz o bloco da peça: as outras se afastam 10 px dela em ,18 s (HTML: Shift + clique duplo,
        /// ftq_desfazerBloco). Devolve se havia bloco.
        /// </summary>
        public bool BreakCluster(TablePiece piece)
        {
            if (piece?.Cluster == null) return false;
            var members = Members(piece);
            History.Remember(members, TableHistory.BreakCluster); // HTML: ftq_desfazerBloco
            foreach (var m in members) m.Cluster = null;
            if (_setup.ReducedMotion) return true;
            foreach (var m in members)
            {
                if (m == piece) continue;
                var d = m.Position - piece.Position;
                var len = Polygons.Hypot(d.x, d.y);
                if (len == 0) len = 1;
                Move(m, m.Position + d / len * BreakPush, BreakDuration, 0);
            }

            return true;
        }

        // HTML: ftq_livreParaBloco; peça num tapete não gruda (D08). Montes e filtros ainda não entram aqui.
        private bool FreeForCluster(TablePiece p) => !p.Placed && !p.Back && !p.Fixed && Piles.MatOf(p) == null;

        /// <summary>
        /// As peças soltas grudam nas vizinhas de vidro que estão, com o mesmo giro, a menos da distância de encaixe
        /// da posição certa em relação a elas (HTML: ftq_unirAoSoltar): o que foi solto anda até a vizinha mais perto,
        /// e ele, o bloco dela e as que ficaram a menos de 60% dessa distância viram um bloco novo.
        /// </summary>
        private void Join(IReadOnlyList<TablePiece> dropped)
        {
            if (!_setup.Clusters || Kind == CutKind.Structure || dropped.Count == 0) return;
            var tol = SnapDistance;
            var pairs = Pairs(dropped, tol);
            if (pairs.Count == 0) return;
            // HTML: ftq_encaixarBloco, lembrar(as soltas e os blocos das vizinhas, "bloco") antes de puxar.
            History.Remember(dropped.Concat(pairs.SelectMany(pr => Members(pr.q))).Distinct().ToList(), TableHistory.Cluster);
            var first = pairs[0];
            foreach (var r in dropped) r.Position += first.shift;
            var cluster = ++_lastCluster;
            var together = new List<TablePiece>(dropped);

            void Add(TablePiece m)
            {
                if (!together.Contains(m)) together.Add(m);
            }

            foreach (var pr in Pairs(dropped, tol))
                if (pr.d < tol * JoinFactor)
                    foreach (var m in Members(pr.q))
                        Add(m);
            foreach (var m in Members(first.q)) Add(m);
            foreach (var r in dropped)
            foreach (var m in Members(r))
                Add(m);
            foreach (var m in together) m.Cluster = cluster;
        }

        private List<(TablePiece q, double2 shift, double d)> Pairs(IReadOnlyList<TablePiece> dropped, double tol)
        {
            var pairs = new List<(TablePiece q, double2 shift, double d)>();
            foreach (var p in dropped)
            {
                if (!FreeForCluster(p) || p.IsLead) continue;
                foreach (var n in p.Shape.Neighbors)
                {
                    var q = _pieces[n];
                    // HTML: q.anim também barra; no porte a peça já está no destino do movimento.
                    if (q == p || q.IsLead || dropped.Contains(q) || !FreeForCluster(q) || q.Held ||
                        q.Rotation != p.Rotation || p.Cluster != null && p.Cluster == q.Cluster) continue;
                    var shift = q.Position - p.Position - RotateQuarter(q.Target - p.Target, p.Rotation);
                    var d = Polygons.Hypot(shift.x, shift.y);
                    if (d < tol) pairs.Add((q, shift, d));
                }
            }

            return pairs.OrderBy(x => x.d).ToList();
        }

        // HTML: ftq_rotV, (dx, dy) → (−dy, dx) a cada quarto de volta.
        private static double2 RotateQuarter(double2 v, int rotation)
        {
            for (var k = 0; k < (rotation % 4 + 4) % 4; k++) v = new double2(-v.y, v.x);
            return v;
        }

        /// <summary>
        /// O ponto <paramref name="world"/> (px da mesa) cai sobre a peça, girada e virada como está (HTML: contem com
        /// $5): dentro de um polígono do vidro; na tira de chumbo, dentro do casco ou perto das linhas.
        /// </summary>
        public bool Contains(TablePiece piece, double2 world)
        {
            var s = BoardScale * piece.ShownScale; // HTML: this.s · (enc ? 1 : escalaVis || 1)
            var at = piece.Placed ? piece.Target : piece.Position;
            double c = (world.x - at.x) / s, l = (world.y - at.y) / s;
            var d = -(piece.Placed ? 0 : piece.Rotation) * math.PI_DBL / 2;
            double m = math.cos(d), h = math.sin(d);
            double g = c * m - l * h, b = c * h + l * m;
            if (piece.Back && !piece.Placed) g = -g;
            var shape = piece.Shape;
            double x = shape.Center.x + g, y = shape.Center.y + b;
            var t = shape.RawBounds;
            if (x < t.x - BoundsSlack || x > t.x + t.z + BoundsSlack || y < t.y - BoundsSlack ||
                y > t.y + t.w + BoundsSlack) return false;
            if (shape.IsLead)
            {
                if (shape.Hull != null && Polygons.Contains(shape.Hull, x, y)) return true;
                foreach (var line in shape.Paths)
                    for (var k = 1; k < line.Length; k++)
                        if (Polygons.DistanceToSegment(x, y, line[k - 1].x, line[k - 1].y, line[k].x, line[k].y) <=
                            shape.HitRadius)
                            return true;
                return false;
            }

            foreach (var poly in shape.Paths)
                if (Polygons.Contains(poly, x, y))
                    return true;
            return false;
        }

        /// <summary>A peça solta mais de cima sob o ponto <paramref name="world"/>, ou null (HTML: pecaEm).</summary>
        public TablePiece PieceAt(double2 world)
        {
            TablePiece best = null;
            foreach (var p in _pieces)
                if (!p.Placed && !p.OffTable && !IsLocked(p) && (best == null || p.Z > best.Z) && Contains(p, world))
                    best = p;
            return best;
        }

        /// <summary>
        /// Como <see cref="PieceAt"/>, mas, se não houver peça no ponto, procura em oito direções a 7 e a 14 px de
        /// tela, para pegar peças finas ou pequenas (HTML: pecaEm, depois gw103_pecaPerto, com o zoom atual).
        /// </summary>
        public TablePiece PieceNear(double2 world, double zoom)
        {
            var hit = PieceAt(world);
            if (hit != null) return hit;
            var r = NearRadius / (zoom != 0 ? zoom : 1);
            foreach (var k in new[] { .5, 1 })
                for (var i = 0; i < 8; i++)
                {
                    var a = i * math.PI_DBL / 4;
                    var p = PieceAt(new double2(world.x + math.cos(a) * r * k, world.y + math.sin(a) * r * k));
                    if (p != null) return p;
                }

            return null;
        }

        /// <summary>
        /// Pega a peça solta: ela vai para cima das outras e acompanha o ponteiro a partir do ponto em que foi pega
        /// (HTML: Q7).
        /// </summary>
        public void Grab(TablePiece piece, double2 world) => Grab(piece, Members(piece), world);

        /// <summary>
        /// D08 · solta o que está na mão sem encaixar nem arrumar, para guardar num monte (HTML: soltarEm com q).
        /// Devolve as peças que estavam na mão.
        /// </summary>
        public IReadOnlyList<TablePiece> ReleaseHeld()
        {
            var dropped = _held.ToList();
            Held = null;
            _held.Clear();
            _grabOffsets.Clear();
            foreach (var p in dropped) p.Held = false;
            return dropped;
        }

        /// <summary>
        /// D08 · pega um grupo: a peça <paramref name="piece"/> e as outras de <paramref name="pieces"/> (a seleção já
        /// com os blocos), que seguem o ponteiro juntas, cada uma à sua distância dele (HTML: Q7 com várias).
        /// </summary>
        public void Grab(TablePiece piece, IEnumerable<TablePiece> pieces, double2 world)
        {
            if (piece == null || piece.Placed) return;
            if (Held != null) Drop();
            Held = piece;
            // HTML: ftq_expandirBloco, a peça pega e depois o resto do grupo.
            _held.Clear();
            _grabOffsets.Clear();
            _held.Add(piece);
            foreach (var m in pieces)
                if (m != piece && !m.Placed && !_held.Contains(m))
                    _held.Add(m);
            if (_held.Count > 1) History.Remember(_held, TableHistory.Group); // HTML: Q7, A.length > 1 && lembrar
            foreach (var m in _held)
            {
                m.Held = true;
                m.Z = ++MaxZ;
                m.Move = null;
                // D04 · HTML: Q7, liftT = 0, tilt = 0, _px = undefined.
                m.LiftTime = 0;
                m.Tilt = 0;
                m.LastX = null;
                m.HeldTime = 0;
                m.Squash = 0;
                m.Pull = 0;
                m.PullStarted = false;
                m.Hover = 0;
                _grabOffsets.Add(m.Position - world);
            }
        }

        /// <summary>
        /// Leva a peça na mão com o ponteiro em <paramref name="world"/>; o ponteiro não passa das bordas da tela
        /// (HTML: pointermove com q, pa).
        /// </summary>
        public void Drag(double2 world, TableCamera camera)
        {
            if (Held == null) return;
            var screen = camera.WorldToScreen(world);
            screen = new double2(math.clamp(screen.x, DragMinX, DragMaxX), math.clamp(screen.y, DragMinY, DragMaxY));
            var at = camera.ScreenToWorld(screen);
            for (var k = 0; k < _held.Count; k++) _held[k].Position = at + _grabOffsets[k];
        }

        /// <summary>
        /// D11 · a câmera andou <paramref name="screenMove"/> px de tela com zoom <paramref name="zoom"/>: as peças na
        /// mão andam o contrário no mundo e ficam sob o ponteiro (HTML: ftq_rolarBorda, p2.x −= dx/c.z).
        /// </summary>
        public void CarryHeld(double2 screenMove, double zoom)
        {
            if (Held == null) return;
            foreach (var p in _held) p.Position -= screenMove / zoom;
        }

        /// <summary>
        /// Solta o que está na mão e tenta encaixar: a peça sozinha, ou a do bloco mais perto do alvo, que leva o
        /// bloco junto. Se nada encaixa, gruda nas vizinhas certas (com a opção dos blocos), e a peça sem bloco que
        /// caiu em cima de outra sai para o lado (HTML: A6, tentarEncaixe, ftq_encaixarBloco, ftq_unirAoSoltar e
        /// desempilhar). Devolve se encaixou.
        /// </summary>
        public bool Drop()
        {
            if (Held == null) return false;
            var dropped = _held.ToList();
            Held = null;
            _held.Clear();
            _grabOffsets.Clear();
            foreach (var p in dropped) p.Held = false;
            if (dropped.Count == 1 && TrySnap(dropped[0]) || SnapCluster(dropped)) return true;
            Join(dropped);
            foreach (var p in dropped)
            {
                p.DropTime = 0; // D04 · HTML: A6, B2.solto = {t: 0}
                if (p.Cluster == null)
                    Unstack(p);
            }
            return false;
        }

        // HTML: ftq_encaixarBloco, em cada bloco a peça mais perto do alvo que encaixa leva o resto (ftq_cascata).
        private bool SnapCluster(List<TablePiece> dropped)
        {
            var ok = false;
            var clusters = dropped.Where(p => p.Cluster != null).Select(p => p.Cluster.Value).Distinct().ToList();
            foreach (var cluster in clusters)
            {
                var members = dropped.Where(p => p.Cluster == cluster)
                    .OrderBy(p => Polygons.Hypot(p.Position.x - p.Target.x, p.Position.y - p.Target.y)).ToList();
                foreach (var p in members)
                    if (TrySnap(p))
                    {
                        ok = true;
                        break;
                    }
            }

            return ok;
        }

        /// <summary>
        /// A peça solta em cima de outras sai para o lugar livre mais perto (HTML: desempilhar): se ela cobre mais de 70%
        /// de alguma peça de baixo, procura em anéis de 6 px (até 26) o primeiro ponto, do mais perto ao mais longe,
        /// dentro da área da casa, onde não cubra mais de 62% de nenhuma, e vai até lá em 0,22 s. Devolve se moveu.
        /// </summary>
        public bool Unstack(TablePiece piece)
        {
            if (piece == null || piece.Placed || piece.Cluster != null) return false;
            const double o = UnstackCell;
            const int rings = UnstackRings;
            var top = Mask(piece);
            int rx = JsRound(piece.Position.x / o), ry = JsRound(piece.Position.y / o);
            var s = TableScatter.PieceBox(piece, BoardScale, piece.Position);
            var below = new List<HashSet<long>>();
            foreach (var h in _pieces)
            {
                if (h == piece || h.Placed || h.Held || h.Z >= piece.Z) continue;
                var g = TableScatter.PieceBox(h, BoardScale, h.Position);
                if (!(g.x < s.x + s.z + rings * o && g.x + g.z > s.x - rings * o && g.y < s.y + s.w + rings * o &&
                      g.y + g.w > s.y - rings * o)) continue;
                int bx = JsRound(h.Position.x / o), by = JsRound(h.Position.y / o);
                var set = new HashSet<long>();
                foreach (var c in Mask(h)) set.Add(Key(c.x + bx, c.y + by));
                below.Add(set);
            }

            if (below.Count == 0) return false;

            // HTML: d(h, g), a maior fração de uma peça de baixo coberta pela de cima deslocada h, g células.
            double Covered(int dx, int dy)
            {
                double best = 0;
                foreach (var set in below)
                {
                    var n = 0;
                    foreach (var c in top)
                        if (set.Contains(Key(c.x + rx + dx, c.y + ry + dy)))
                            n++;
                    if (n > 0) best = math.max(best, (double)n / set.Count);
                }

                return best;
            }

            if (Covered(0, 0) <= .7) return false;
            var z = HomeZoom;
            double x0 = -600 / z + 960, x1 = 960 + 840 / z, y0 = 540 - 460 / z, y1 = 540 + 500 / z;
            for (var h = 1; h <= rings; h++)
            {
                var ring = new List<int2>();
                for (var b = -h; b <= h; b++)
                for (var y = -h; y <= h; y++)
                    if (math.max(math.abs(b), math.abs(y)) == h)
                        ring.Add(new int2(b, y));
                foreach (var d in ring.OrderBy(d => Polygons.Hypot(d.x, d.y)))
                {
                    double x = piece.Position.x + d.x * o, y = piece.Position.y + d.y * o;
                    if (x < x0 || x > x1 || y < y0 || y > y1 || Covered(d.x, d.y) > .62) continue;
                    Move(piece, new double2(x, y), UnstackDuration, 0);
                    return true;
                }
            }

            return false;
        }

        private List<int2> Mask(TablePiece piece)
        {
            if (_masks.TryGetValue(piece, out var m) && m.rotation == piece.Rotation && m.back == piece.Back)
                return m.cells;
            var cells = TablePieceMask.Cells(piece, BoardScale, UnstackCell);
            _masks[piece] = (piece.Rotation, piece.Back, cells);
            return cells;
        }

        private static long Key(int x, int y) => (long)x * 4096 + y;

        // D08 · o z seguinte, por cima de todas (HTML: ++zmax).
        internal int NextZ() => ++MaxZ;

        // D08 · as faixas livres que a câmera vê, em coordenadas da mesa (HTML: _zonasCam).
        internal List<ScatterZone> CameraZones(TableCamera camera) =>
            TableScatter.CameraZones(camera, _setup, Kind == CutKind.Structure && GlassBoxOpen < 1, ManualPile,
                Piles.MatRects);

        // D08 · arruma as peças na grade livre do que a câmera vê, com animação (HTML: _layout(a, r, _zonasCam(), 1, o)).
        internal void LayoutInView(IList<TablePiece> pieces, TableCamera camera, CutRandom random) =>
            Layout(pieces, random, CameraZones(camera), true);

        // D08 · a peça sai do bloco; se sobra uma só, ela também fica solta (HTML: ftq_sairDoBloco).
        internal void LeaveCluster(TablePiece piece)
        {
            if (piece.Cluster is not int g) return;
            piece.Cluster = null;
            var rest = _pieces.Where(q => q.Cluster == g).ToList();
            if (rest.Count == 1) rest[0].Cluster = null;
        }

        /// <summary>
        /// HTML: _layout. Na grade livre (<see cref="FreeGrid"/>), cada peça, da maior para a menor, tenta 400 pontos
        /// sorteados nas zonas e fica no de menor custo da máscara (célula livre 0, ocupada 1, fora das zonas 3, tabuleiro
        /// 6, fora da grade 8), parando no primeiro sem custo; o lugar escolhido é marcado com uma célula de folga.
        /// </summary>
        private void Layout(IList<TablePiece> pieces, CutRandom o, IReadOnlyList<ScatterZone> zones, bool animate)
        {
            var grid = FreeGrid(zones, Piles.MatRects);
            const double l = GridCell;
            List<int2> MaskOf(TablePiece p) => _setup.GridMasks?[p.Shape.Index] ?? TablePieceMask.Cells(p, BoardScale, l);

            void Mark(List<int2> mask, int cx, int cy)
            {
                foreach (var c in mask)
                {
                    int v = c.x + cx, s = c.y + cy;
                    for (var dz = -1; dz <= 1; dz++)
                    for (var dc = -1; dc <= 1; dc++)
                    {
                        int e = v + dc, w = s + dz;
                        if (e >= 0 && w >= 0 && e < GridWidth && w < GridHeight && grid[w * GridWidth + e] == 0)
                            grid[w * GridWidth + e] = 1;
                    }
                }
            }

            var included = new HashSet<TablePiece>(pieces);
            foreach (var y in _pieces)
                if (!included.Contains(y) && !y.Placed && !y.OffTable)
                    Mark(MaskOf(y), JsRound((y.Position.x - GridOriginX) / l),
                        JsRound((y.Position.y - GridOriginY) / l));

            int[] cost = { 0, 1, 2, 3, 6 };
            foreach (var y in pieces.OrderByDescending(p => p.Shape.Area).ToList())
            {
                var mask = MaskOf(y);
                int2? best = null;
                var bestCost = int.MaxValue;
                for (var z = 0; z < GridTries; z++)
                {
                    var r = zones[o.NextInt(zones.Count)].Rect;
                    var e = JsRound((r.x + o.Next() * r.z - GridOriginX) / l);
                    var w = JsRound((r.y + o.Next() * r.w - GridOriginY) / l);
                    var b = 0;
                    foreach (var c in mask)
                    {
                        int px = c.x + e, py = c.y + w;
                        if (px < 0 || py < 0 || px >= GridWidth || py >= GridHeight)
                        {
                            b += 8;
                            continue;
                        }

                        b += cost[grid[py * GridWidth + px]];
                        if (b >= bestCost) break;
                    }

                    if (b >= bestCost) continue;
                    bestCost = b;
                    best = new int2(e, w);
                    if (b == 0) break;
                }

                if (best == null) continue;
                Mark(mask, best.Value.x, best.Value.y);
                var to = new double2(best.Value.x * l + GridOriginX, best.Value.y * l + GridOriginY);
                if (animate) Move(y, to, PieceMove.DefaultDuration, 0);
                else y.Position = to;
            }
        }

        /// <summary>
        /// HTML: _gradeLivre, a grade de 10 px que cobre a mesa (Qc): 3 fora das zonas, 0 dentro, 4 no tabuleiro com 8
        /// px de recuo, e 4 nos tapetes dos montes com a aba (D08: 10 px dos lados, 44 em cima, 10 embaixo).
        /// </summary>
        private static byte[] FreeGrid(IReadOnlyList<ScatterZone> zones, IReadOnlyList<double4> mats)
        {
            var g = new byte[GridWidth * GridHeight];
            for (var k = 0; k < g.Length; k++) g[k] = 3;

            void Fill(double4 r, byte value, bool onlyOutside)
            {
                int y0 = math.max(0, (int)math.floor((r.y - GridOriginY) / GridCell));
                int y1 = math.min(GridHeight, (int)math.ceil((r.y + r.w - GridOriginY) / GridCell));
                int x0 = math.max(0, (int)math.floor((r.x - GridOriginX) / GridCell));
                int x1 = math.min(GridWidth, (int)math.ceil((r.x + r.z - GridOriginX) / GridCell));
                for (var h = y0; h < y1; h++)
                for (var x = x0; x < x1; x++)
                    if (!onlyOutside || g[h * GridWidth + x] == 3)
                        g[h * GridWidth + x] = value;
            }

            foreach (var z in zones) Fill(z.Rect, 0, true);
            var j = TableLayout.Board;
            Fill(new double4(j.x + 8, j.y + 8, j.z - 16, j.w - 16), 4, false);
            foreach (var d in mats) Fill(new double4(d.x - 10, d.y - 44, d.z + 20, d.w + 54), 4, false);
            return g;
        }

        private static int JsRound(double v) => (int)math.floor(v + .5);

        /// <summary>D04 · a peça que assenta chegou ao alvo, no fim do puxão (HTML: settle.contato, cb.contato).</summary>
        public event Action<TablePiece> SettleContact;

        /// <summary>
        /// D04 · avança <paramref name="dt"/> s o assentar das peças encaixadas: no fim do puxão avisa o contato
        /// (<see cref="SettleContact"/>) e, passada a duração, a peça fica no lugar (HTML: atualizar, settle.t += dt).
        /// Devolve se alguma peça assentava.
        /// </summary>
        public bool AdvanceSettle(double dt)
        {
            var any = false;
            foreach (var p in _pieces)
            {
                if (p.Settle is not PieceSettle s) continue;
                any = true;
                p.SettleTime += dt;
                if (!p.SettleContact && p.SettleTime >= s.Pull)
                {
                    p.SettleContact = true;
                    _effects.Add(new SnapEffect(SnapEffectKind.Flash, p, 0, FlashDuration));
                    LightUp(p);
                    SettleContact?.Invoke(p);
                }
                if (p.SettleTime >= s.Duration) p.Settle = null;
            }
            return any;
        }

        private const double DropTime = .12, DropDepth = .02; // HTML: solto, 1 − ,02 · sen(π · min(1, t / ,12))
        private const double BreathTime = .2, BreathDepth = .05; // HTML: respira, 1 + ,05 · sen(π · min(1, t / ,2))

        /// <summary>
        /// D04 · avança <paramref name="dt"/> s o afundar da peça solta sem encaixar (,12 s) e o respirar da peça limpa
        /// de vez (,2 s) (HTML: atualizar, solto.t e respira.t). Devolve se alguma peça os tinha.
        /// </summary>
        public bool AdvancePop(double dt)
        {
            var any = false;
            foreach (var p in _pieces)
            {
                if (p.DropTime is double d)
                {
                    any = true;
                    p.DropTime = d + dt >= DropTime ? (double?)null : d + dt;
                }
                if (p.BreathTime is double r)
                {
                    any = true;
                    p.BreathTime = r + dt >= BreathTime ? (double?)null : r + dt;
                }
            }
            return any;
        }

        /// <summary>
        /// D04 · a escala da arte da peça pelo afundar e pelo respirar (HTML: _desenharPeca, g); 1 com movimento
        /// reduzido.
        /// </summary>
        public double PopOf(TablePiece piece)
        {
            if (_setup.ReducedMotion) return 1;
            var g = 1.0;
            if (piece.DropTime is double d) g *= 1 - DropDepth * math.sin(math.PI_DBL * math.min(1, d / DropTime));
            if (piece.BreathTime is double r) g *= 1 + BreathDepth * math.sin(math.PI_DBL * math.min(1, r / BreathTime));
            return g;
        }

        private const double FlashDuration = .32; // HTML: pisca, dur ,32
        private const double LightDuration = .4, LightAlpha = .35; // HTML: _ftxAcender, a peça
        private const double NeighborLightDuration = .32, NeighborLightAlpha = .16, NeighborLightStep = .04;
        private const int NeighborLightCount = 4;
        private const double NeighborLightReach = 1.7, BoundsMargin = 4; // HTML: max(bb.w, bb.h) · s · 1,7; bb = bbBruto ± 4/s

        private readonly List<SnapEffect> _effects = new List<SnapEffect>();

        /// <summary>D04 · os efeitos do encaixe em curso, na ordem em que nasceram (HTML: fx).</summary>
        public IReadOnlyList<SnapEffect> Effects => _effects;

        /// <summary>
        /// D04 · a peça que fez contato acende, e as 4 encaixadas paradas mais perto (alvo a menos de
        /// max(bb.w, bb.h) · s · 1,7) acendem depois, cada uma ,04 s após a anterior (HTML: _ftxAcender).
        /// </summary>
        private void LightUp(TablePiece piece)
        {
            _effects.Add(new SnapEffect(SnapEffectKind.Light, piece, 0, LightDuration, LightAlpha));
            var b = piece.Shape.RawBounds;
            var reach = (math.max(b.z, b.w) * BoardScale + 2 * BoundsMargin) * NeighborLightReach;
            var near = _pieces
                .Where(n => n != piece && n.Placed && !n.Settle.HasValue
                    && math.distance(n.Target, piece.Target) < reach)
                .OrderBy(n => math.distance(n.Target, piece.Target)).Take(NeighborLightCount).ToList();
            for (var k = 0; k < near.Count; k++)
                _effects.Add(new SnapEffect(SnapEffectKind.Light, near[k], -NeighborLightStep * (k + 1),
                    NeighborLightDuration, NeighborLightAlpha));
        }

        /// <summary>
        /// D04 · avança <paramref name="dt"/> s os efeitos do encaixe e tira os que acabaram (HTML: atualizar,
        /// fx.t += dt, filter t &lt; dur). Devolve se havia algum.
        /// </summary>
        public bool AdvanceSnapEffects(double dt)
        {
            if (_effects.Count == 0) return false;
            foreach (var e in _effects) e.Time += dt;
            _effects.RemoveAll(e => e.Time >= e.Duration);
            return true;
        }

        /// <summary>
        /// D04 · onde a peça é desenhada: assentando, do ponto onde encaixou ao alvo com k = t² no puxão, o ângulo
        /// indo à volta inteira e, no quique, a escala 1 − ,02 · sen(π · t); fora disso, no alvo, sem giro e inteira
        /// (HTML: _desenharPeca com settle).
        /// </summary>
        public SettlePose SettleOf(TablePiece piece)
        {
            if (piece.Settle is not PieceSettle s) return new SettlePose(piece.Target, 0, 1);
            var t = piece.SettleTime;
            var b = s.Pull > 0 ? math.saturate(t / s.Pull) : 1;
            var k = b * b;
            var scale = 1.0;
            if (s.Bounce > 0 && t > s.Pull)
                scale = 1 - PieceSettle.BounceDepth * math.sin(math.PI_DBL * math.saturate((t - s.Pull) / s.Bounce));
            return new SettlePose(math.lerp(s.From, piece.Target, k), math.lerp(s.FromAngle, s.FinalAngle, k), scale);
        }

        /// <summary>Termina movimentos e assentares em curso (HTML: GWflush, por corte).</summary>
        public void FinishMotion()
        {
            foreach (var p in _pieces)
            {
                p.Move = null;
                p.Settle = null;
            }
        }

        /// <summary>
        /// HTML: _inicial, com a semente da encomenda: o restauro parcial (a região das peças que já vêm no lugar cresce
        /// pelas vizinhas a partir de uma peça sorteada, sem a do motivo escondido) e as peças sujas (as primeiras das
        /// não fixas embaralhadas, as do meio antes das da borda).
        /// </summary>
        private void Restore(StainedGlass glass)
        {
            var o = new CutRandom(_setup.PieceSeed);
            var glassPieces = _pieces.Where(p => !p.IsLead).ToList();
            if (_setup.PartialPercent > 0 && glassPieces.Count > 0)
            {
                var n = JsRound(glassPieces.Count * _setup.PartialPercent / 100.0);
                var motif = HiddenMotifs.Place(glass);
                // HTML: c = b => !P0(v, b, $5), a peça com o motivo escondido não vem pronta.
                bool Allowed(TablePiece b) => motif == null || !ContainsDesignPoint(b.Shape, motif.Center);
                var allowed = glassPieces.Where(Allowed).ToList();
                var first = allowed[o.NextInt(allowed.Count)];
                var queue = new List<TablePiece> { first };
                var seen = new HashSet<int> { first.Shape.Index };
                var grown = new List<TablePiece>();
                while (queue.Count > 0 && grown.Count < n)
                {
                    var b = queue[0];
                    queue.RemoveAt(0);
                    grown.Add(b);
                    foreach (var y in o.Shuffle(b.Shape.Neighbors.ToList()))
                    {
                        var x = y >= 0 && y < _pieces.Count && !_pieces[y].IsLead ? _pieces[y] : null;
                        if (x == null || seen.Contains(x.Shape.Index) || !Allowed(x)) continue;
                        seen.Add(x.Shape.Index);
                        queue.Add(x);
                    }
                    if (queue.Count == 0 && grown.Count < n)
                    {
                        var rest = allowed.Where(x => !seen.Contains(x.Shape.Index)).ToList();
                        if (rest.Count == 0) continue;
                        var x = rest[o.NextInt(rest.Count)];
                        seen.Add(x.Shape.Index);
                        queue.Add(x);
                    }
                }
                foreach (var b in grown)
                {
                    b.Fixed = b.Placed = true;
                    b.Position = b.Target;
                }
            }

            if (_setup.DirtyCount > 0)
            {
                var free = glassPieces.Where(p => !p.Fixed).ToList();
                var middle = o.Shuffle(free.Where(p => !p.Shape.Border).ToList());
                var border = o.Shuffle(free.Where(p => p.Shape.Border).ToList());
                // HTML: d.suja = new e0(h9(d), Q1(d.id) ^ semente, false, sujeiraTipo).
                foreach (var p in middle.Concat(border).Take(_setup.DirtyCount))
                {
                    p.Dirt = NewDirt(glass, p);
                    // HTML: gr, sujeiraMantida[A.i] === 0 ? suja.limparTudo() : suja.deTexto(F), só nas A.suja.
                    if (_setup.KeptDirt != null && _setup.KeptDirt.TryGetValue(p.Shape.Index, out var kept))
                    {
                        if (kept == null) p.Dirt.CleanAll();
                        else p.Dirt.FromText(kept);
                    }
                }
            }
        }

        private DirtMask NewDirt(StainedGlass glass, TablePiece p)
        {
            var box = PieceSpriteLayout.ForPaths(glass, p.Shape.Paths, 1);
            var bb = new double4(box.X, box.Y, box.Width, box.Height);
            var inside = DirtMask.InsideFor(bb, q => ContainsDesignPoint(p.Shape, q));
            return new DirtMask(inside, DirtMask.SeedFor(p.Shape.Id, _setup.PieceSeed), _setup.DirtKind, box: bb);
        }

        /// <summary>
        /// A sujeira de cada peça que chegou suja, para recomeçar o vitral sem sujar de novo o que já foi limpo: o
        /// texto da máscara, ou null para a peça limpa (HTML: sujeiraAtual, 0 para a limpa). Vai para o
        /// <see cref="TableSetup.KeptDirt"/> da mesa nova.
        /// </summary>
        public Dictionary<int, string> CurrentDirt()
        {
            var kept = new Dictionary<int, string>();
            foreach (var p in _pieces)
                if (p.Dirt != null)
                    kept[p.Shape.Index] = p.Dirt.Clean ? null : p.Dirt.ToText();
            return kept;
        }

        // HTML: $5 no vidro: fora da caixa bruta com 12 px de folga não pega; senão, algum polígono contém o ponto.
        internal static bool ContainsDesignPoint(TablePieceShape shape, double2 point)
        {
            var b = shape.RawBounds;
            if (point.x < b.x - 12 || point.x > b.x + b.z + 12 || point.y < b.y - 12 || point.y > b.y + b.w + 12)
                return false;
            foreach (var poly in shape.Paths)
                if (Polygons.Contains(poly, point.x, point.y)) return true;
            return false;
        }

        /// <summary>HTML: _inicial, depois do restauro: giros, viradas e o espalhar com a sementeMesa.</summary>
        private void Open(bool partial)
        {
            var t = new CutRandom(_setup.Seed);
            var r = _pieces.Where(p => !p.Fixed).ToList();
            if (_setup.Rotation) DrawRotations(r, t);
            if (_setup.Flips) DrawFlips(r, t);

            if (Kind == CutKind.Structure)
            {
                var leads = r.Where(p => p.IsLead).ToList();
                SpreadColumns(t.Shuffle(leads.ToList()), false);
                FeltsUnder(leads);
                Pile(r.Where(p => !p.IsLead), TableScatter.GlassBox, t);
            }
            else if (_setup.ManualSeparation)
            {
                var home = ChooseHome(r);
                if (home != null) HomeZoom = home.Zoom;
                BigTableZoom = home?.BigTableZoom;
                Pile(r, TableScatter.ManualPile, t);
                ManualPile = true;
            }
            else
            {
                SpreadColumns(t.Shuffle(r.ToList()), false);
                if (!_setup.ReducedMotion && !partial) ExitBox(r, t);
            }

            var z = 1;
            foreach (var p in t.Shuffle(r.ToList())) p.Z = z++;
            MaxZ = z;
        }

        /// <summary>HTML: _sortearGiros. Se todas saírem sem giro, uma ganha 1 a 3 quartos de volta.</summary>
        private static void DrawRotations(List<TablePiece> pieces, CutRandom t)
        {
            if (pieces.Count == 0) return;
            foreach (var p in pieces) SetRotation(p, t.NextInt(4));
            if (pieces.All(p => p.Rotation == 0)) SetRotation(pieces[t.NextInt(pieces.Count)], 1 + t.NextInt(3));
        }

        private static void SetRotation(TablePiece p, int rot)
        {
            p.Rotation = rot;
            p.Angle = rot * math.PI_DBL / 2;
        }

        /// <summary>HTML: _sortearVersos. 30% do vidro vira; com mais de duas peças, pelo menos uma.</summary>
        private static void DrawFlips(List<TablePiece> pieces, CutRandom t)
        {
            var glass = pieces.Where(p => !p.IsLead).ToList();
            foreach (var p in glass) p.Back = t.Next() < .3;
            if (glass.Count > 2 && !glass.Any(p => p.Back)) glass[t.NextInt(glass.Count)].Back = true;
        }

        private ScatterHome ChooseHome(IReadOnlyList<TablePiece> pieces) =>
            TableScatter.ChooseHome(pieces, BoardScale, _pieces.Count(p => !p.IsLead), Kind == CutKind.Structure,
                _setup, Kind == CutKind.Structure && GlassBoxOpen < 1, ManualPile);

        /// <summary>HTML: _espalharColunas. As colunas são preenchidas do meio da tela para fora.</summary>
        private void SpreadColumns(IList<TablePiece> pieces, bool animate)
        {
            var home = ChooseHome(pieces.ToList());
            if (home == null)
            {
                // HTML: sem casa nas faixas livres, zCasa = ,6 e a arrumação em grade com C2(7) nas zonas a ,6.
                HomeZoom = GridHomeZoom;
                BigTableZoom = null;
                Layout(pieces, new CutRandom(GridSeed), TableScatter.WorldZones(GridHomeZoom, _setup,
                    Kind == CutKind.Structure && GlassBoxOpen < 1, ManualPile, Piles.MatRects), animate);
                return;
            }
            HomeZoom = home.Zoom;
            BigTableZoom = home.BigTableZoom;
            var order = home.Positions
                .Select((p, k) => (p, k))
                .OrderBy(e => math.sqrt(math.lengthsq(e.p.Position - new double2(960, 540))))
                .ThenBy(e => e.k)
                .Select(e => e.p)
                .ToList();
            var s = order.Count;
            for (var l = 0; l < s; l++)
            {
                var (piece, to) = (order[l].Piece, order[l].Position);
                if (animate && !_setup.ReducedMotion)
                    Move(piece, to, ColumnDuration, l / (double)math.max(1, s) * ColumnSpread);
                else if (animate) Move(piece, to, PieceMove.DefaultDuration, 0);
                else piece.Position = to;
            }
        }

        /// <summary>HTML: _inicial, as peças saem da caixa do monte (p1) para onde foram espalhadas.</summary>
        private void ExitBox(List<TablePiece> pieces, CutRandom t)
        {
            var box = TableScatter.ManualPile;
            var c = new double2(box.x + box.z / 2, box.y + box.w / 2);
            var order = pieces.Select((p, k) => (p, k))
                .OrderBy(e => math.distance(e.p.Position, c)).ThenBy(e => e.k).Select(e => e.p).ToList();
            for (var d = 0; d < order.Count; d++)
            {
                var p = order[d];
                var to = p.Position;
                p.Position = new double2(c.x + t.Between(-ExitJitterX, ExitJitterX),
                    c.y + t.Between(-ExitJitterY, ExitJitterY));
                Move(p, to, ExitDuration, ExitDelay + d / (double)order.Count * ExitSpread);
            }

            ExitedBox = true;
        }

        private static void Move(TablePiece piece, double2 to, double duration, double delay)
        {
            // HTML: mover parte de x, y, que só chega ao destino no fim da animação; um movimento novo por cima de outro
            // ainda em curso parte, por corte, de onde o anterior partia.
            var from = piece.Move?.From ?? piece.Position;
            piece.Move = new PieceMove(from, to, duration, delay);
            piece.Position = to;
        }

        /// <summary>HTML: _monte, as peças num monte no meio do retângulo (30–70% da largura, 32–68% da altura).</summary>
        private static void Pile(IEnumerable<TablePiece> pieces, double4 rect, CutRandom t)
        {
            foreach (var p in pieces)
            {
                var x = rect.x + rect.z * t.Between(.3, .7);
                var y = rect.y + rect.w * t.Between(.32, .68);
                p.Position = new double2(x, y);
            }
        }

        /// <summary>HTML: _feltroSob, um feltro sob as tiras à esquerda, à direita e por cima do tabuleiro.</summary>
        private void FeltsUnder(List<TablePiece> leads)
        {
            _felts.Clear();
            var j = TableLayout.Board;
            foreach (var side in new[] { -1, 1, 0 })
            {
                var group = leads.Where(c => side < 0 ? c.Position.x < j.x
                    : side > 0 ? c.Position.x > j.x + j.z
                    : c.Position.x >= j.x && c.Position.x <= j.x + j.z).ToList();
                if (group.Count == 0) continue;
                double x0 = double.PositiveInfinity, y0 = double.PositiveInfinity;
                double x1 = double.NegativeInfinity, y1 = double.NegativeInfinity;
                foreach (var c in group)
                {
                    var b = TableScatter.PieceBox(c, BoardScale, c.Position);
                    x0 = math.min(x0, b.x);
                    y0 = math.min(y0, b.y);
                    x1 = math.max(x1, b.x + b.z);
                    y1 = math.max(y1, b.y + b.w);
                }

                _felts.Add(new double4(x0 - FeltMargin, y0 - FeltMargin, x1 - x0 + FeltMargin * 2,
                    y1 - y0 + FeltMargin * 2));
            }
        }

        private static bool OnScreen(TableCamera camera, double2 p)
        {
            var s = p * camera.TargetZoom + new double2(camera.TargetX, camera.TargetY);
            return s.x > OnScreenMargin && s.x < TableLayout.ScreenWidth - OnScreenMargin &&
                   s.y > OnScreenMargin && s.y < TableLayout.ScreenHeight - OnScreenMargin;
        }
    }
}
