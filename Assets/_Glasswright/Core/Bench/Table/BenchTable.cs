using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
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
    public sealed class BenchTable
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
        private const int UnstackRings = 26; // HTML: desempilhar, i = 26
        private const double UnstackDuration = .22; // HTML: mover(a, x, M, .22)

        // HTML: pa, o ponteiro da peça arrastada fica dentro de x 120–1700 e y 100–1060 da tela.
        private const double DragMinX = 120, DragMaxX = 1700, DragMinY = 100, DragMaxY = 1060;

        private readonly TableSetup _setup;
        private readonly List<TablePiece> _pieces;
        private readonly List<double4> _felts = new List<double4>();
        private readonly bool _leadless;
        private int _respreads;
        private double2 _grabOffset;
        private readonly Dictionary<TablePiece, (int rotation, bool back, List<int2> cells)> _masks =
            new Dictionary<TablePiece, (int, bool, List<int2>)>();

        public BenchTable(StainedGlass glass, BenchCut cut, TableSetup setup,
            IReadOnlyCollection<int> fixedPieces = null)
        {
            _setup = setup ?? throw new ArgumentNullException(nameof(setup));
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

            Open(fixedPieces != null && fixedPieces.Count > 0);
        }

        /// <summary>As opções com que a mesa foi aberta (giros, viradas, encaixe…).</summary>
        public TableSetup Setup => _setup;

        /// <summary>Uma peça acabou de encaixar (HTML: cb.encaixe).</summary>
        public event Action<TablePiece> Snapped;

        /// <summary>Todas as peças encaixaram (HTML: cb.completo).</summary>
        public event Action Completed;

        public CutKind Kind { get; }

        /// <summary>Escala do desenho no tabuleiro (HTML: s).</summary>
        public double BoardScale { get; }

        /// <summary>As peças na ordem da mesa (chumbo antes do vidro).</summary>
        public IReadOnlyList<TablePiece> Pieces => _pieces;

        /// <summary>Zoom de casa, em que as peças espalhadas cabem na tela (HTML: zCasa).</summary>
        public double HomeZoom { get; private set; } = 1;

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

        /// <summary>Todas as peças encaixadas (HTML: completo).</summary>
        public bool Complete { get; private set; }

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

        /// <summary>Peças fora do lugar (HTML: soltas()).</summary>
        public IEnumerable<TablePiece> Loose => _pieces.Where(p => !p.Placed);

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
        /// Espalha de novo as peças soltas em volta do tabuleiro, com outra arrumação a cada vez (HTML: espalhar).
        /// Centraliza a câmera se alguma peça ficar fora da tela.
        /// </summary>
        public void Respread(TableCamera camera)
        {
            var loose = Loose.ToList();
            if (Kind == CutKind.Structure && GlassBoxOpen < 1) loose = loose.Where(p => p.IsLead).ToList();
            ManualPile = false;
            _respreads++;
            var seed = _setup.Seed ^ unchecked((uint)((ulong)_respreads * RespreadSalt));
            SpreadColumns(new CutRandom(seed).Shuffle(loose), true);
            camera.HomeZoom = HomeZoom;
            camera.BigTableZoom = BigTableZoom;
            if (!loose.All(p => OnScreen(camera, p.Position))) camera.Center(false);
        }

        /// <summary>Abre a caixa do vidro do corte de estrutura e espalha as peças (HTML: caixaAberta ≥ 1 → espalhar).</summary>
        public void OpenGlassBox(TableCamera camera)
        {
            if (GlassBoxOpen >= 1) return;
            GlassBoxOpen = 1;
            Respread(camera);
        }

        /// <summary>Gira a peça um quarto de volta no sentido horário (HTML: girar).</summary>
        public void Rotate(TablePiece piece)
        {
            if (piece == null || piece.Placed) return;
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
            piece.Settle = new PieceSettle(piece.Position, piece.Angle, _setup.ReducedMotion);
            piece.Placed = true;
            piece.Move = null;
            piece.Position = piece.Target;
            piece.Angle = 0; // HTML: a encaixada é desenhada com ângulo 0 depois de assentar
            Snapped?.Invoke(piece);
            if (!Complete && _pieces.All(p => p.Placed))
            {
                Complete = true;
                Completed?.Invoke();
            }

            return true;
        }

        /// <summary>
        /// O ponto <paramref name="world"/> (px da mesa) cai sobre a peça, girada e virada como está (HTML: contem com
        /// $5): dentro de um polígono do vidro; na tira de chumbo, dentro do casco ou perto das linhas.
        /// </summary>
        public bool Contains(TablePiece piece, double2 world)
        {
            var s = BoardScale;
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
                if (!p.Placed && (best == null || p.Z > best.Z) && Contains(p, world))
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
        public void Grab(TablePiece piece, double2 world)
        {
            if (piece == null || piece.Placed) return;
            if (Held != null) Drop();
            Held = piece;
            piece.Held = true;
            piece.Z = ++MaxZ;
            piece.Move = null;
            _grabOffset = piece.Position - world;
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
            Held.Position = camera.ScreenToWorld(screen) + _grabOffset;
        }

        /// <summary>
        /// Solta a peça na mão e tenta encaixá-la; se não encaixa e caiu em cima de outra, sai para o lado (HTML: A6,
        /// tentarEncaixe e desempilhar). Devolve se encaixou.
        /// </summary>
        public bool Drop()
        {
            var piece = Held;
            if (piece == null) return false;
            Held = null;
            piece.Held = false;
            if (TrySnap(piece)) return true;
            Unstack(piece);
            return false;
        }

        /// <summary>
        /// A peça solta em cima de outras sai para o lugar livre mais perto (HTML: desempilhar): se ela cobre mais de 70%
        /// de alguma peça de baixo, procura em anéis de 6 px (até 26) o primeiro ponto, do mais perto ao mais longe,
        /// dentro da área da casa, onde não cubra mais de 62% de nenhuma, e vai até lá em 0,22 s. Devolve se moveu.
        /// </summary>
        public bool Unstack(TablePiece piece)
        {
            if (piece == null || piece.Placed) return false;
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

        private static int JsRound(double v) => (int)math.floor(v + .5);

        /// <summary>Termina movimentos e assentares em curso (HTML: GWflush, por corte).</summary>
        public void FinishMotion()
        {
            foreach (var p in _pieces)
            {
                p.Move = null;
                p.Settle = null;
            }
        }

        /// <summary>HTML: _inicial, sem restauro parcial e sem sujeira (D01, D03).</summary>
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
            // HTML: sem casa, zCasa = ,6 e _layout (grade com máscaras). Não acontece ao abrir nenhuma mesa do jogo
            // (verificado em todos os vitrais, cortes e tamanhos); fica para os montes (D08).
            if (home == null) throw new NotSupportedException("As peças não cabem nas faixas livres da mesa.");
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
