using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D08 · os tapetes de feltro dos montes (HTML: tapetes, noTapete, tapeteDe, pecasNoTapete, estenderTapete,
    /// moverTapete, soltarTapete, arrumarTapete, recolherTapete, guardarTapete, tirarTapete, alca, alcaEm e
    /// tapeteVisivel). O tapete é um retângulo na mesa; as peças dele são as soltas com o centro dentro, sem marca.
    /// </summary>
    public sealed partial class TablePiles
    {
        private const double MatMinCell = 40, MatCellGap = 10, MatPad = 18; // HTML: _medidaTapete
        private const double MatColumnsFactor = 1.7; // HTML: ceil(√(i·1,7))
        private const double MatGridDuration = .32, MatGridDelay = .01; // HTML: _gradeNoTapete
        private const double MatDropDuration = .26; // HTML: soltarTapete, mover(c, …, .26)
        private const double MatGatherDuration = .3; // HTML: recolherTapete, mover(d, …, .3)
        private const double MatGatherMin = 200, MatGatherCells = 2.4;
        private const double HandleHeight = 32, HandleInset = 12, HandleDrop = 3, HandleMinWidth = 80;
        private const double HandleLabelDefault = 110, HandleLabelExtra = 62, HandleHitBelow = 4; // HTML: alca, alcaEm
        private const double BoardGap = 18, MatGapX = 14, MatGapTop = 46, MatGapH = 60, HandleClear = 34;
        private const double SideStep = 2, BelowStep = 36; // HTML: _semColisao, os quatro lados de cada obstáculo
        private const double IntruderGap = 6, IntruderTop = 40; // HTML: _invade
        private const double ZoneMargin = 20, ZoneMarginH = 50, ZoneTopOffset = 16, ZoneTop = 40; // HTML: _lugarTapete
        private const double Epsilon = 1e-6;

        // HTML: _lugarTapete sem zona, (1500, 560) da tela; estenderTapete, as peças partem de (1800, 540).
        private static readonly double2 MatFallbackScreen = new double2(1500, 560);

        // HTML: tapeteVisivel, a área útil da tela (G9) com 4 px de folga e 40 em cima.
        private const double UsableX0 = 150, UsableX1 = 1700, UsableY0 = 112, UsableY1 = 1056;

        private const uint MatSalt = 69069; // o HTML sorteia com Date.now; aqui a semente da mesa e a vez
        private int _matShuffles;

        /// <summary>Os montes com tapete na mesa, na ordem do trilho (HTML: tapetes).</summary>
        public IEnumerable<TablePile> WithMats => _piles.Where(p => p.Mat != null);

        /// <summary>Os retângulos dos tapetes, no mundo da mesa.</summary>
        internal IReadOnlyList<double4> MatRects => WithMats.Select(p => p.Mat.Value).ToList();

        /// <summary>A peça está solta com o centro no tapete do monte (HTML: noTapete).</summary>
        public bool OnMat(TablePiece piece, TablePile pile)
        {
            if (pile.Mat is not double4 t || piece.Placed || piece.OffTable) return false;
            var p = piece.Position;
            return p.x >= t.x && p.x <= t.x + t.z && p.y >= t.y && p.y <= t.y + t.w;
        }

        /// <summary>O monte em cujo tapete a peça está, ou null (HTML: tapeteDe).</summary>
        public TablePile MatOf(TablePiece piece)
        {
            if (piece.Placed || piece.Pile != null) return null;
            foreach (var pile in _piles)
                if (pile.Mat != null && OnMat(piece, pile))
                    return pile;
            return null;
        }

        /// <summary>As peças no tapete do monte, na ordem da mesa (HTML: pecasNoTapete).</summary>
        public IReadOnlyList<TablePiece> PiecesOnMat(TablePile pile) =>
            pile.Mat == null ? new List<TablePiece>() : _table.Pieces.Where(p => OnMat(p, pile)).ToList();

        /// <summary>Quantas peças estão em algum tapete (HTML: pecasEmTapetes).</summary>
        public int PiecesOnMats => WithMats.Sum(p => PiecesOnMat(p).Count);

        /// <summary>
        /// A medida do tapete para as peças, com no máximo <paramref name="maxColumns"/> colunas (HTML: _medidaTapete):
        /// células do maior lado das caixas (no mínimo 40) + 10, min(máximo, n, ⌈√(n·1,7)⌉) colunas e 18 px de borda.
        /// </summary>
        public MatMeasure MeasureMat(IReadOnlyList<TablePiece> pieces, int maxColumns = int.MaxValue)
        {
            var biggest = MatMinCell;
            foreach (var p in pieces)
            {
                var b = TableScatter.PieceBox(p, _table.BoardScale, double2.zero);
                biggest = math.max(biggest, math.max(b.z, b.w));
            }

            var n = math.max(1, pieces.Count);
            var cols = math.max(1, math.min(maxColumns, math.min(n, (int)math.ceil(math.sqrt(n * MatColumnsFactor)))));
            return new MatMeasure(biggest + MatCellGap, cols, (n + cols - 1) / cols, MatPad);
        }

        /// <summary>
        /// "Estender num tapete" / "Pôr no tapete": as guardadas saem do trilho para o tapete do monte, em grade com as
        /// que já estão nele. Sem tapete, ele nasce no maior espaço livre que a câmera vê, longe do tabuleiro e dos
        /// outros; com tapete, cresce para baixo (nunca estreita). As soltas que ficam por baixo saem para o lado
        /// (HTML: estenderTapete). Devolve quantas saíram do trilho.
        /// </summary>
        public int ExtendMat(TablePile pile, TableCamera camera)
        {
            if (!_piles.Contains(pile)) return 0;
            var stored = PiecesIn(pile);
            var onMat = PiecesOnMat(pile);
            if (stored.Count == 0 && onMat.Count == 0) return 0;
            var all = onMat.Concat(stored).ToList();
            _table.History.Remember(all, TableHistory.Mat);
            if (pile.Mat is double4 mat)
            {
                var n = MeasureMat(all);
                var size = MeasureMat(all, FitColumns(mat.z, n)).Size;
                pile.Mat = NoCollision(new double4(mat.x, mat.y, math.max(mat.z, size.x), size.y), pile);
            }
            else pile.Mat = PlaceMat(all, camera);

            var from = camera.ScreenToWorld(RailScreen);
            foreach (var p in stored)
            {
                p.Pile = null;
                p.Held = false;
                p.Move = null;
                p.Position = from;
            }

            GridOnMat(pile, all);
            PushOut(pile, all, camera);
            return stored.Count;
        }

        /// <summary>
        /// Arrasta o tapete <paramref name="delta"/> no mundo da mesa, com as peças que estavam nele quando a aba foi
        /// pega; um movimento em curso termina antes (HTML: moverTapete).
        /// </summary>
        public void MoveMat(TablePile pile, double2 delta, IReadOnlyList<TablePiece> members)
        {
            if (pile.Mat is not double4 m) return;
            pile.Mat = new double4(m.x + delta.x, m.y + delta.y, m.z, m.w);
            foreach (var p in members)
            {
                if (p.Placed || p.OffTable) continue;
                p.Move = null;
                p.Position += delta;
            }
        }

        /// <summary>
        /// Solta o tapete: se caiu sobre o tabuleiro ou outro tapete, anda até o lugar livre mais perto em ,26 s com as
        /// peças; as soltas que ficaram por baixo saem (HTML: soltarTapete).
        /// </summary>
        public void DropMat(TablePile pile, IReadOnlyList<TablePiece> members, TableCamera camera)
        {
            if (pile.Mat is not double4 r) return;
            var s = NoCollision(r, pile);
            var d = s.xy - r.xy;
            if (d.x != 0 || d.y != 0)
            {
                pile.Mat = s;
                foreach (var p in members)
                    if (!p.Placed && !p.OffTable)
                        _table.Slide(p, p.Position + d, MatDropDuration);
            }

            PushOut(pile, members, camera);
        }

        /// <summary>
        /// "Arrumar": as peças do tapete em grade, com as colunas que cabem na largura dele; o tapete se ajusta (HTML:
        /// arrumarTapete). Devolve quantas.
        /// </summary>
        public int TidyMat(TablePile pile, TableCamera camera)
        {
            if (pile.Mat is not double4 m) return 0;
            var t = PiecesOnMat(pile);
            _table.History.Remember(t, TableHistory.TidyMat); // HTML: arrumarTapete lembra antes de ver se há peças
            if (t.Count == 0) return 0;
            var size = MeasureMat(t, FitColumns(m.z, MeasureMat(t))).Size;
            pile.Mat = NoCollision(new double4(m.x, m.y, size.x, size.y), pile);
            GridOnMat(pile, t);
            PushOut(pile, t, camera);
            return t.Count;
        }

        /// <summary>
        /// "Recolher": o tapete encolhe para no máximo max(200, 2,4 células) de lado e as peças se amontoam no meio dele,
        /// em ordem sorteada (HTML: recolherTapete). Devolve quantas.
        /// </summary>
        public int GatherMat(TablePile pile)
        {
            if (pile.Mat is not double4 i) return 0;
            var t = PiecesOnMat(pile);
            if (t.Count == 0) return 0;
            _table.History.Remember(t, TableHistory.GatherMat);
            var cell = MeasureMat(t).Cell;
            var side = math.max(MatGatherMin, cell * MatGatherCells);
            var m = NoCollision(new double4(i.x, i.y, math.min(i.z, side), math.min(i.w, side)), pile);
            pile.Mat = m;
            var center = new double2(m.x + m.z / 2, m.y + m.w / 2);
            var l = math.max(8, (math.min(m.z, m.w) - cell) / 2 - 12);
            var rnd = NextRandom();
            foreach (var p in rnd.Shuffle(t.ToList()))
            {
                _table.Slide(p, center + new double2(rnd.Between(-l, l), rnd.Between(-l, l)), MatGatherDuration);
                p.Z = _table.NextZ();
            }

            return t.Count;
        }

        /// <summary>"Guardar no trilho": as peças do tapete voltam ao monte e o tapete sai (HTML: guardarTapete).</summary>
        public int StoreMat(TablePile pile)
        {
            if (pile.Mat == null) return 0;
            var t = PiecesOnMat(pile);
            _table.History.Remember(t, TableHistory.StoreMat);
            foreach (var p in t) Store(p, pile);
            pile.Mat = null;
            return t.Count;
        }

        /// <summary>
        /// "Tirar o tapete": o tapete sai e as peças ficam na mesa; o monte sem guardadas sai do trilho (HTML:
        /// tirarTapete). Devolve quantas estavam nele.
        /// </summary>
        public int RemoveMat(TablePile pile)
        {
            if (pile.Mat == null) return 0;
            var t = PiecesOnMat(pile);
            _table.History.Remember(t, TableHistory.RemoveMat);
            pile.Mat = null;
            if (PiecesIn(pile).Count == 0) _piles.Remove(pile);
            return t.Count;
        }

        /// <summary>
        /// A aba do tapete no mundo da mesa com o zoom <paramref name="zoom"/>: 32 px de tela de altura, 12 px para
        /// dentro, 3 px sobre a borda de cima, larga o nome + 62 px (entre 80 px e a largura do tapete − 24) (HTML:
        /// alca).
        /// </summary>
        public double4 Handle(TablePile pile, double zoom)
        {
            var t = pile.Mat ?? default;
            var h = HandleHeight / zoom;
            var label = pile.HandleLabelWidth > 0 ? pile.HandleLabelWidth : HandleLabelDefault;
            var w = math.max(HandleMinWidth / zoom, math.min(t.z - HandleInset * 2 / zoom, (label + HandleLabelExtra) / zoom));
            return new double4(t.x + HandleInset / zoom, t.y - h + HandleDrop / zoom, w, h);
        }

        /// <summary>
        /// O monte cuja aba está sob o ponto, o de cima primeiro, com 4 px de tela de folga embaixo (HTML: alcaEm).
        /// </summary>
        public TablePile HandleAt(double2 world, double zoom)
        {
            for (var k = _piles.Count - 1; k >= 0; k--)
            {
                var pile = _piles[k];
                if (pile.Mat == null) continue;
                var r = Handle(pile, zoom);
                if (world.x >= r.x && world.x <= r.x + r.z && world.y >= r.y &&
                    world.y <= r.y + r.w + HandleHitBelow / zoom)
                    return pile;
            }

            return null;
        }

        /// <summary>
        /// O tapete inteiro, com a aba, cabe na área útil da tela (HTML: tapeteVisivel); sem tapete, true.
        /// </summary>
        public bool MatVisible(TablePile pile, TableCamera camera)
        {
            if (pile.Mat is not double4 o) return true;
            var t = camera.WorldToScreen(new double2(o.x, o.y - HandleClear / camera.Zoom));
            var r = camera.WorldToScreen(new double2(o.x + o.z, o.y + o.w));
            return t.x >= UsableX0 - 4 && t.y >= UsableY0 - 40 && r.x <= UsableX1 + 4 && r.y <= UsableY1 + 4;
        }

        // HTML: ⌊(largura − borda·2) / célula + 1e-6⌋, no mínimo 1.
        private static int FitColumns(double width, MatMeasure m) =>
            math.max(1, (int)math.floor((width - m.Pad * 2) / m.Cell + Epsilon));

        // HTML: _lugarTapete. A maior faixa livre onde o tapete cabe com folga; senão a mais larga, com as colunas que
        // cabem nela; sem faixa, centrado em (1500, 560) da tela.
        private double4 PlaceMat(IReadOnlyList<TablePiece> pieces, TableCamera camera)
        {
            var o = MeasureMat(pieces);
            var size = o.Size;
            var zones = _table.CameraZones(camera);
            var fit = zones.Where(z => z.Rect.z >= size.x + ZoneMargin && z.Rect.w >= size.y + ZoneMarginH)
                .OrderByDescending(z => z.Rect.z * z.Rect.w).ToList();
            double4? r = fit.Count > 0 ? fit[0].Rect : (double4?)null;
            if (r == null && zones.Count > 0)
            {
                r = zones.OrderByDescending(z => z.Rect.z).First().Rect;
                size = MeasureMat(pieces,
                    math.max(1, (int)math.floor((r.Value.z - ZoneMargin - o.Pad * 2) / o.Cell + Epsilon))).Size;
            }

            if (r == null)
            {
                var c = camera.ScreenToWorld(MatFallbackScreen);
                return NoCollision(new double4(c.x - size.x / 2, c.y - size.y / 2, size.x, size.y), null);
            }

            var z0 = r.Value;
            var x = z0.x + (z0.z - size.x) / 2;
            var y = size.y + ZoneMarginH <= z0.w ? z0.y + (z0.w - size.y) / 2 + ZoneTopOffset : z0.y + ZoneTop;
            return NoCollision(new double4(x, y, size.x, size.y), null);
        }

        // HTML: _semColisao. Se o tapete (com a aba, 34 px acima) bate no tabuleiro (+18) ou noutro tapete (com a folga
        // da aba), vai para o lugar livre mais perto entre os quatro lados de cada obstáculo; sem nenhum, fica.
        private double4 NoCollision(double4 a, TablePile except)
        {
            var j = TableLayout.Board;
            var blocks = new List<double4> { new double4(j.x - BoardGap, j.y - BoardGap, j.z + BoardGap * 2, j.w + BoardGap * 2) };
            foreach (var p in _piles)
                if (p != except && p.Mat is double4 n)
                    blocks.Add(new double4(n.x - MatGapX, n.y - MatGapTop, n.z + MatGapX * 2, n.w + MatGapH));

            bool Hits(double4 n) => blocks.Any(c =>
                n.x < c.x + c.z && c.x < n.x + n.z && n.y - HandleClear < c.y + c.w && c.y < n.y + n.w);

            if (!Hits(a)) return a;
            var options = new List<double4>();
            foreach (var c in blocks)
            {
                options.Add(new double4(c.x - a.z - SideStep, a.y, a.z, a.w));
                options.Add(new double4(c.x + c.z + SideStep, a.y, a.z, a.w));
                options.Add(new double4(a.x, c.y - a.w - SideStep, a.z, a.w));
                options.Add(new double4(a.x, c.y + c.w + BelowStep, a.z, a.w));
            }

            var free = options.Where(n => !Hits(n)).OrderBy(n => math.distance(n.xy, a.xy)).ToList();
            return free.Count > 0 ? free[0] : a;
        }

        // HTML: _gradeNoTapete. As peças em linhas (pela linha da célula onde estão, depois por x), cada uma centrada na
        // sua célula, em ,32 s com ,01 s de atraso por peça, por cima das outras.
        private void GridOnMat(TablePile pile, IReadOnlyList<TablePiece> pieces)
        {
            if (pieces.Count == 0 || pile.Mat is not double4 r) return;
            var m = MeasureMat(pieces);
            var cols = FitColumns(r.z, m);
            var s = m.Cell;
            var order = pieces.OrderBy(p => JsRound(p.Position.y / s)).ThenBy(p => p.Position.x).ToList();
            for (var d = 0; d < order.Count; d++)
            {
                var p = order[d];
                var b = TableScatter.PieceBox(p, _table.BoardScale, double2.zero);
                var to = new double2(r.x + m.Pad + d % cols * s + s / 2 - b.x - b.z / 2,
                    r.y + m.Pad + d / cols * s + s / 2 - b.y - b.w / 2);
                _table.Slide(p, to, MatGridDuration, d * MatGridDelay);
                p.Z = _table.NextZ();
            }
        }

        // HTML: _tirarIntrusos. As soltas que invadem o tapete (a caixa a menos de 6 px dele, ou 40 em cima, pela aba) e
        // não são dele nem estão noutro tapete saem para a grade livre que a câmera vê.
        private void PushOut(TablePile pile, IReadOnlyList<TablePiece> members, TableCamera camera)
        {
            if (pile.Mat is not double4 r) return;
            var keep = new HashSet<TablePiece>(members);
            var out_ = _table.Pieces.Where(n => !keep.Contains(n) && !n.Placed && !n.OffTable && !n.Held &&
                                               Invades(n, r) && (MatOf(n) ?? pile) == pile).ToList();
            if (out_.Count == 0) return;
            _table.LayoutInView(out_, camera, NextRandom());
        }

        private bool Invades(TablePiece piece, double4 o)
        {
            var t = TableScatter.PieceBox(piece, _table.BoardScale, piece.Position);
            return t.x < o.x + o.z + IntruderGap && t.x + t.z > o.x - IntruderGap && t.y < o.y + o.w + IntruderGap &&
                   t.y + t.w > o.y - IntruderTop;
        }

        private CutRandom NextRandom()
        {
            _matShuffles++;
            return new CutRandom(_table.Setup.Seed ^ unchecked((uint)_matShuffles * MatSalt));
        }

        private static int JsRound(double v) => (int)math.floor(v + .5);
    }
}
