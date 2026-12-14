using System.Collections.Generic;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.State;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D10 · a mão que ensina um gesto (HTML: A5, criada pelo k7): conta o tempo desde que nasceu e, passado o atraso do
    /// gesto, acende e anda o laço do desenho até o jogador fazer o gesto (n0) ou a etapa mudar (encerrar). Uma por vez
    /// na mesa. O pedido de limpar vira varrer na limpeza rápida e com o Pano macio (I7). O desenho de cada quadro vai em
    /// formas do canvas (<see cref="CanvasShape"/>) e na pose da mão (<see cref="GestureHandPose"/>).
    /// </summary>
    public sealed class TableGestureHand
    {
        /// <summary>A área que a mão do varrer percorre, a bandeja da limpeza (HTML: I1 = {560, 200, 800, 560}).</summary>
        public static readonly double4 SweepArea = new double4(560, 200, 800, 560);

        /// <summary>Escala da mão dos gestos (HTML: _mao com s, 1,05).</summary>
        public const double HandScale = 1.05;

        /// <summary>O alfa da mão (HTML: globalAlpha ,8 · aparecer).</summary>
        public const double HandAlpha = .8;

        /// <summary>O preenchimento da mão dos gestos (HTML: _mao, rgba(255,248,236,.92)); o contorno é o da mão-guia, sem
        /// sombra.</summary>
        public static readonly ArtColor HandFill = ArtColor.Rgba(255, 248, 236, .92);

        // HTML: as cores do desenhar.
        private static readonly ArtColor Cloth = ArtColor.Rgba(255, 243, 214, 1); // #FFF3D6
        private static readonly ArtColor Dots = ArtColor.Rgba(255, 214, 120, .9);
        private static readonly ArtColor Arrow = ArtColor.Rgba(246, 216, 143, 1); // #F6D88F

        // HTML: o tempo do aparecer (o2(t / ,4)) e o teto de ,9 no movimento reduzido.
        private const double FadeIn = .4, ReducedCap = .9;

        // HTML: o pontilhado do soldar, setLineDash([2, 12]).
        private const double DashOn = 2, DashOff = 12;

        public TableGestureHand(GestureKind kind, double clothRadius = TableCloth.DefaultRadius)
        {
            Kind = kind;
            ClothRadius = clothRadius;
            Delay = DelayOf(kind);
        }

        public GestureKind Kind { get; }

        /// <summary>O raio do pano no círculo do limpar (HTML: o.raio, c0(): 26, ou 40 com o Pano macio).</summary>
        public double ClothRadius { get; }

        /// <summary>Segundos parado até a mão acender (HTML: o.atraso).</summary>
        public double Delay { get; }

        /// <summary>Segundos desde que a mão nasceu (HTML: parado; o A5 não tem mexeu chamado na bancada).</summary>
        public double Idle { get; private set; }

        /// <summary>O relógio do desenho, desde que acendeu (HTML: t).</summary>
        public double Time { get; private set; }

        public bool Ended { get; private set; }

        /// <summary>HTML: ativa = !encerrada && parado ≥ atraso.</summary>
        public bool Active => !Ended && Idle >= Delay;

        /// <summary>O atraso de cada gesto (HTML: k7: limpar e varrer 3,5 s, soldar 2,5 s, girar ,9 s).</summary>
        public static double DelayOf(GestureKind kind) => kind switch
        {
            GestureKind.Solder => 2.5,
            GestureKind.Rotate => .9,
            _ => 3.5,
        };

        /// <summary>O nome do gesto nos flags do HTML (f.s.flags.maoGesto): o varrer conta como limpar.</summary>
        public static string FlagOf(GestureKind kind) => kind switch
        {
            GestureKind.Solder => "soldar",
            GestureKind.Rotate => "girar",
            _ => "limpar",
        };

        /// <summary>
        /// A mão do gesto nasce (HTML: sa e k7): o girar também no modo livre, os outros só fora dele; nunca depois que o
        /// jogador já fez o gesto.
        /// </summary>
        /// <param name="done">Os gestos já feitos (no jogo, <see cref="GameState.GestureHandsDone"/>).</param>
        public static bool Starts(GestureKind kind, bool freeTable, ISet<string> done) =>
            (kind == GestureKind.Rotate || !freeTable) && !done.Contains(FlagOf(kind));

        /// <summary>O pedido de limpar na limpeza rápida ou com o Pano macio vira varrer (HTML: k7 com I7()).</summary>
        public static GestureKind CleanKind(bool quickCleaning, bool softCloth) =>
            quickCleaning || softCloth ? GestureKind.Sweep : GestureKind.Clean;

        /// <summary>O jogador fez o gesto: não ensina mais (HTML: n0, flags.maoGesto[tipo] = true).</summary>
        public static void MarkDone(ISet<string> done, GestureKind kind) => done.Add(FlagOf(kind));

        /// <summary>
        /// A peça que a mão do limpar esfrega: a primeira suja ainda na bandeja da limpeza (HTML: k7, peca: pecas.find(suja
        /// &amp;&amp; !limpa &amp;&amp; naBandejaLimpeza)); null sem nenhuma.
        /// </summary>
        public static TablePiece CleanPiece(BenchTable table)
        {
            foreach (var p in table.Pieces)
                if (p.Dirt != null && !p.Dirt.Clean && p.InCleaningTray)
                    return p;
            return null;
        }

        /// <summary>
        /// A peça como alvo da mão: onde está, a caixa do desenho com a folga de 4 px da tela (HTML: bb = bbBruto ± 4 / s),
        /// a escala vista e a da mesa.
        /// </summary>
        public static GestureTarget PieceTarget(TablePiece piece, double boardScale)
        {
            var b = piece.Shape.RawBounds;
            var pad = 4 / boardScale;
            return GestureTarget.Piece(piece.Placed ? piece.Target : piece.Position,
                new double4(b.x - pad, b.y - pad, b.z + pad * 2, b.w + pad * 2), piece.ShownScale, boardScale);
        }

        /// <summary>
        /// O caminho da mão do soldar: 21 pontos em linha da base do ferro até a primeira junta-chave, ou até o meio do
        /// tabuleiro sem chaves (HTML: GWSoldaInstall, this.pts de posBase a esc[0]).
        /// </summary>
        public static IReadOnlyList<double2> SolderPath(SolderPlan plan)
        {
            var b = TableSolder.IronHome;
            var k = plan.Keys.Count > 0 ? plan.Keys[0].Position : TableLayout.Board.xy + TableLayout.Board.zw / 2;
            var pts = new double2[21];
            for (var i = 0; i <= 20; i++) pts[i] = b + (k - b) * (i / 20.0);
            return pts;
        }

        /// <summary>Some sem marcar o gesto: a etapa mudou (HTML: encerrar).</summary>
        public void End() => Ended = true;

        /// <summary>O passo da mesa (HTML: atualizar): conta o tempo e anda o relógio só com a mão acesa.</summary>
        public void Advance(double dt)
        {
            if (Ended) return;
            Idle += dt;
            Time = Idle >= Delay ? Time + dt : 0;
        }

        /// <summary>
        /// O desenho do quadro (HTML: desenhar), acrescentado a <paramref name="into"/> (os pontos das linhas em
        /// <paramref name="points"/>), no mundo da mesa:
        /// limpar, o círculo do pano indo e voltando sobre a peça em zigue-zague (laço de 2,4 s); varrer, a faixa larga
        /// que atravessa a bandeja em ondas (2,6 s); soldar, o pontilhado da base do ferro até onde a mão chegou, ,45
        /// do caminho em 2 s (laço de 3 s); girar, o arco com a seta em volta da peça (1,6 s) e o rótulo acima dele.
        /// </summary>
        public GestureHandPose Draw(bool reducedMotion, GestureTarget target, List<CanvasShape> into, List<double2> points)
        {
            if (!Active) return default;
            var o = Time;
            var f = math.clamp(o / FadeIn, 0, 1) * (reducedMotion ? ReducedCap : 1);
            switch (Kind)
            {
                case GestureKind.Clean:
                {
                    if (!target.HasPiece) return default;
                    var p = target.Position;
                    var s = math.max(target.Box.z, target.Box.w) * target.BoardScale * target.Scale * .42;
                    var i = o % 2.4 / 2.4;
                    var n = i * 4 % 1;
                    var even = (int)math.floor(i * 4) % 2 == 0;
                    var at = new double2(p.x + s * (even ? -1 + 2 * n : 1 - 2 * n), p.y + s * (-.6 + 1.2 * i));
                    into.Add(CanvasShape.Arc(at, ClothRadius, 0, math.PI_DBL * 2, CanvasPaint.Solid(Cloth), .35 * f, 3));
                    return Hand(at, f);
                }
                case GestureKind.Sweep:
                {
                    var r = SweepArea;
                    var s = o % 2.6 / 2.6;
                    var i = GlassBox.Ease(math.clamp(s / .7, 0, 1));
                    var n = 1 - math.clamp((s - .8) / .2, 0, 1);
                    var c = r.x + r.z * .1;
                    var at = new double2(c + r.z * .8 * i, r.y + r.w * .55 + math.sin(i * math.PI_DBL * 3) * 14);
                    var start = points.Count;
                    points.Add(new double2(c, r.y + r.w * .55));
                    points.Add(at);
                    into.Add(CanvasShape.Path(start, 2, false, CanvasPaint.Solid(Cloth), .32 * f * n, 34));
                    return Hand(at, f * n);
                }
                case GestureKind.Solder:
                {
                    var pts = target.Points;
                    if (pts == null || pts.Count == 0) return default;
                    var n = Reach(pts.Count, o);
                    Dash(pts, n, CanvasPaint.Solid(Dots), .55 * f, 6, into, points);
                    return Hand(pts[n], f);
                }
                default:
                {
                    if (!target.HasPiece) return default;
                    var p = target.Position;
                    var s = math.max(target.Box.z, target.Box.w) * target.BoardScale * .7 + 14;
                    var i = -math.PI_DBL * .9 + o % 1.6 * .4;
                    var end = i + math.PI_DBL * .55;
                    var paint = CanvasPaint.Solid(Arrow);
                    into.Add(CanvasShape.Arc(p, s, i, end, paint, .85 * f, 5));
                    var tip = p + new double2(math.cos(end), math.sin(end)) * s;
                    var l = end + math.PI_DBL / 2;
                    var start = points.Count;
                    points.Add(tip + new double2(math.cos(l), math.sin(l)) * 12);
                    points.Add(tip + new double2(math.cos(l + 2.4), math.sin(l + 2.4)) * 10);
                    points.Add(tip + new double2(math.cos(l - 2.4), math.sin(l - 2.4)) * 10);
                    into.Add(CanvasShape.Path(start, 3, true, paint, .85 * f));
                    return new GestureHandPose(false, default, 0, true, new double2(p.x, p.y - s - 26), .85 * f);
                }
            }
        }

        /// <summary>
        /// Até que ponto do caminho a mão do soldar chegou (HTML: s = max(2, floor(n · ,45)), i = o2((t % 3 − ,3) / 2),
        /// min(s − 1, floor(i · (s − 1)))).
        /// </summary>
        public static int Reach(int count, double time)
        {
            var s = math.max(2, (int)math.floor(count * .45));
            var i = math.clamp((time % 3 - .3) / 2, 0, 1);
            return math.min(s - 1, (int)math.floor(i * (s - 1)));
        }

        /// <summary>
        /// A linha quebrada de <paramref name="pts"/>[0] a <paramref name="pts"/>[<paramref name="last"/>] com o traço
        /// do canvas em [2, 12] (setLineDash): cada traço é um trecho de pontas redondas, contado do começo da linha e
        /// seguindo pelas quinas. Sem trecho (só o moveTo) não desenha nada.
        /// </summary>
        public static void Dash(IReadOnlyList<double2> pts, int last, CanvasPaint paint, double alpha, double width,
            List<CanvasShape> into, List<double2> points)
        {
            var period = DashOn + DashOff;
            var walked = 0.0;
            for (var k = 0; k < last; k++)
            {
                var a = pts[k];
                var b = pts[k + 1];
                var len = math.distance(a, b);
                if (len <= 0) continue;
                var dir = (b - a) / len;
                // O primeiro traço que ainda cobre este trecho.
                var d0 = math.floor(walked / period) * period;
                for (var d = d0; d < walked + len; d += period)
                {
                    var from = math.max(d, walked);
                    var to = math.min(d + DashOn, walked + len);
                    if (to <= from) continue;
                    var start = points.Count;
                    points.Add(a + dir * (from - walked));
                    points.Add(a + dir * (to - walked));
                    into.Add(CanvasShape.Path(start, 2, false, paint, alpha, width));
                }
                walked += len;
            }
        }

        // HTML: _mao(a, x, y, t, true): translate(x − 18, y − 8), escala 1,05, alfa ,8 · t.
        private static GestureHandPose Hand(double2 at, double fade) =>
            new GestureHandPose(true, at + TableGuideHand.HandOffset, HandAlpha * fade);
    }
}
