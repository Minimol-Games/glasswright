using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04 · as contas do espalhar: a caixa de uma peça girada ou virada, as faixas livres da tela em volta do
    /// tabuleiro, o empacotador de colunas e o zoom de casa em que todas as peças cabem (HTML: C7.caixaPeca,
    /// _zonasTela, _zonasMundo, _empacotar, _escolherCasaV3 e ftq_escolherCasa, a mesa grande).
    /// </summary>
    public static class TableScatter
    {
        /// <summary>Folga entre peças e colunas no empacotador (HTML: tr = 16).</summary>
        public const double Gap = 16;

        /// <summary>Monte da separação manual, em px da mesa (HTML: p1).</summary>
        public static readonly double4 ManualPile = new double4(1410, 560, 280, 300);

        /// <summary>Caixa do vidro do corte de estrutura, em px da mesa (HTML: v5).</summary>
        public static readonly double4 GlassBox = new double4(1396, 380, 300, 300);

        // HTML: G9() com a interface em tamanho normal (R.uiK = 1): a área útil da tela.
        private const double UsableX0 = 150, UsableX1 = 1700, UsableY0 = 112, UsableY1 = 1056;
        private const double BoardMargin = 12; // HTML: _zonasTela, o tabuleiro mais 12 px
        private const double MinZone = 36; // HTML: _zonasTela, zonas menores que 36 px somem

        // HTML: or() com R.uiK = 1, a barra de ferramentas embaixo; ftq_zonasExtra, a faixa do alto à direita e a reserva.
        private static readonly double4 Toolbar = new double4(640, 970, 640, 110);
        private static readonly double4 TopRight = new double4(1536, 92, 384, 46);
        private static readonly double4 ReserveArea = new double4(132, 150, 362, 530);
        private static readonly double4 ObjectiveStrip = new double4(560, 150, 800, 118); // HTML: o.objetivo
        private static readonly double4 ReferenceArea = new double4(1392, 740, 316, 246); // HTML: m6

        // HTML: _escolherCasaV3, zoom de 1 até ,6 em passos de ,04.
        private const double HomeZoomStep = .04, HomeZoomMin = .6;

        // HTML: FTQ_B04 = { alvo: 44, zMax: 1.1, fator: 2.2 }, e a mesa grande só com 100 peças de vidro ou mais.
        private const double LegibleSide = 44, LegibleMaxZoom = 1.1, BigFactorMax = 2.2;
        private const int BigTableMinPieces = 100;

        /// <summary>
        /// Caixa de <paramref name="piece"/> com o centro em <paramref name="at"/>, girada e virada como está, em px da
        /// mesa: x, y, largura, altura (HTML: caixaPeca(p, x, y) com escala 1).
        /// </summary>
        public static double4 PieceBox(TablePiece piece, double boardScale, double2 at)
        {
            var b = piece.Shape.RawBounds;
            var c = piece.Shape.Center;
            // HTML: l = Math.round(cos(rot·π/2)), d = Math.round(sin(rot·π/2)).
            int cos, sin;
            switch (piece.Rotation & 3)
            {
                case 0: cos = 1; sin = 0; break;
                case 1: cos = 0; sin = 1; break;
                case 2: cos = -1; sin = 0; break;
                default: cos = 0; sin = -1; break;
            }

            double x0 = double.PositiveInfinity, y0 = double.PositiveInfinity;
            double x1 = double.NegativeInfinity, y1 = double.NegativeInfinity;
            for (var k = 0; k < 4; k++)
            {
                var v = (k & 1) == 0 ? b.x - c.x : b.x + b.z - c.x;
                var s = (k & 2) == 0 ? b.y - c.y : b.y + b.w - c.y;
                var z = piece.Back ? -v : v;
                var px = (z * cos - s * sin) * boardScale;
                var py = (z * sin + s * cos) * boardScale;
                x0 = math.min(x0, px);
                y0 = math.min(y0, py);
                x1 = math.max(x1, px);
                y1 = math.max(y1, py);
            }

            double w = x1 - x0, h = y1 - y0;
            return new double4(at.x + (x0 + x1) / 2 - w / 2, at.y + (y0 + y1) / 2 - h / 2, w, h);
        }

        /// <summary>
        /// As faixas livres da tela em volta do tabuleiro com zoom <paramref name="zoom"/> centrado, sem o que a
        /// interface ocupa (HTML: _zonasTela).
        /// </summary>
        public static List<ScatterZone> ScreenZones(double zoom, TableSetup setup, bool glassBoxClosed,
            bool manualPile, IReadOnlyList<double4> mats = null) =>
            Zones(zoom, 960 * (1 - zoom), 540 * (1 - zoom), setup, glassBoxClosed, manualPile, MinZone, mats, false);

        /// <summary>
        /// D08 · as faixas livres em volta do tabuleiro com a câmera como vai ficar (zoom e posição alvo), sem o que a
        /// interface ocupa, levadas ao mundo da mesa; zonas menores que 60 px somem e, se nada sobra, fica uma faixa de
        /// 300 px à esquerda (HTML: _zonasCam). Os tapetes <paramref name="mats"/> (no mundo) também ocupam, com a aba.
        /// </summary>
        public static List<ScatterZone> CameraZones(TableCamera camera, TableSetup setup, bool glassBoxClosed,
            bool manualPile, IReadOnlyList<double4> mats = null)
        {
            double z = camera.TargetZoom, ox = camera.TargetX, oy = camera.TargetY;
            var zones = Zones(z, ox, oy, setup, glassBoxClosed, manualPile, CameraMinZone, mats, true);
            if (zones.Count == 0)
                zones.Add(new ScatterZone(new double4(UsableX0, UsableY0, 300, UsableY1 - UsableY0), -1));
            for (var k = 0; k < zones.Count; k++)
            {
                var r = zones[k].Rect;
                zones[k] = new ScatterZone(new double4((r.x - ox) / z, (r.y - oy) / z, r.z / z, r.w / z),
                    zones[k].Side);
            }

            return zones;
        }

        // HTML: ftq_zonasExtra, inf_dir, inf_esq e sup_dir.
        private static double4 CornerArea(CameraCorner corner) => corner switch
        {
            CameraCorner.BottomLeft => new double4(0, 820, 420, 260),
            CameraCorner.TopRight => new double4(1500, 0, 420, 260),
            _ => new double4(1500, 820, 420, 260),
        };

        private const double CameraMinZone = 60; // HTML: _zonasCam, h.w >= 60 && h.h >= 60

        // As faixas na tela com o mundo levado por x·zoom + ox, y·zoom + oy.
        private static List<ScatterZone> Zones(double zoom, double ox, double oy, TableSetup setup,
            bool glassBoxClosed, bool manualPile, double minZone, IReadOnlyList<double4> mats, bool camera)
        {
            var j = TableLayout.Board;
            double left = j.x * zoom + ox - BoardMargin, right = (j.x + j.z) * zoom + ox + BoardMargin;
            double top = j.y * zoom + oy - BoardMargin, bottom = (j.y + j.w) * zoom + oy + BoardMargin;
            var zones = new List<ScatterZone>
            {
                new ScatterZone(new double4(UsableX0, UsableY0, left - UsableX0, UsableY1 - UsableY0), -1),
                new ScatterZone(new double4(right, UsableY0, UsableX1 - right, UsableY1 - UsableY0), 1),
                new ScatterZone(new double4(left, UsableY0, right - left, top - UsableY0), 1),
                new ScatterZone(new double4(left, bottom, right - left, UsableY1 - bottom), 1),
            };

            double4 ToScreen(double4 r) => new double4(r.x * zoom + ox, r.y * zoom + oy, r.z * zoom, r.w * zoom);
            var blocked = new List<double4> { Toolbar, TopRight };
            if (setup.Reserve) blocked.Add(ReserveArea);
            if (setup.CameraCorner != CameraCorner.None) blocked.Add(CornerArea(setup.CameraCorner));
            if (setup.Saucer) blocked.Add(ToScreen(new double4(j.x - 240, j.y + j.w - 120, 220, 130)));
            if (setup.Objective) blocked.Add(ObjectiveStrip);
            if (setup.ReferenceWindow) blocked.Add(ReferenceArea);
            if (glassBoxClosed)
                blocked.Add(ToScreen(new double4(GlassBox.x - 14, GlassBox.y - 14, GlassBox.z + 28,
                    GlassBox.w + 40)));
            if (manualPile)
                blocked.Add(ToScreen(new double4(ManualPile.x - 14, ManualPile.y - 14, ManualPile.z + 28,
                    ManualPile.w + 70)));

            // D08 · os tapetes e as abas: na câmera, 10 px em volta e 32 px de tela em cima (_zonasCam); na tela da
            // casa, 10 px dos lados, 40 em cima e 10 embaixo (_zonasTela).
            if (mats != null)
                foreach (var g in mats)
                    blocked.Add(camera
                        ? new double4((g.x - 10) * zoom + ox, (g.y - 10) * zoom + oy - 32, (g.z + 20) * zoom,
                            (g.w + 20) * zoom + 32)
                        : ToScreen(new double4(g.x - 10, g.y - 40, g.z + 20, g.w + 50)));

            foreach (var b in blocked)
            {
                var next = new List<ScatterZone>(zones.Count + 4);
                foreach (var zz in zones) Subtract(zz, b, next);
                zones = next;
            }

            zones.RemoveAll(zz => zz.Rect.z < minZone || zz.Rect.w < minZone);
            return zones;
        }

        /// <summary>As <see cref="ScreenZones"/> levadas ao mundo da mesa com o mesmo zoom (HTML: _zonasMundo).</summary>
        public static List<ScatterZone> WorldZones(double zoom, TableSetup setup, bool glassBoxClosed, bool manualPile,
            IReadOnlyList<double4> mats = null)
        {
            var zones = ScreenZones(zoom, setup, glassBoxClosed, manualPile, mats);
            double ox = 960 * (1 - zoom), oy = 540 * (1 - zoom);
            for (var k = 0; k < zones.Count; k++)
            {
                var r = zones[k].Rect;
                zones[k] = new ScatterZone(new double4((r.x - ox) / zoom, (r.y - oy) / zoom, r.z / zoom, r.w / zoom),
                    zones[k].Side);
            }

            return zones;
        }

        /// <summary>
        /// Põe <paramref name="pieces"/>, na ordem, em colunas dentro das <paramref name="zones"/>, uma zona de cada
        /// vez em rodízio; devolve null se não couberem todas (HTML: _empacotar).
        /// </summary>
        public static List<PackedPiece> Pack(IReadOnlyList<TablePiece> pieces, IReadOnlyList<ScatterZone> zones,
            double boardScale, double gap = Gap)
        {
            var boxes = new double4[pieces.Count];
            for (var k = 0; k < pieces.Count; k++) boxes[k] = PieceBox(pieces[k], boardScale, double2.zero);
            var cursor = new double[zones.Count];
            var full = new bool[zones.Count];
            for (var k = 0; k < zones.Count; k++)
            {
                var r = zones[k].Rect;
                cursor[k] = zones[k].Side < 0 ? r.x + r.z - gap / 2 : r.x + gap / 2;
            }

            var placed = new List<PackedPiece>(pieces.Count);
            var column = new List<double>();
            int n = 0, turn = 0, idle = 0;
            while (n < pieces.Count && idle < zones.Count)
            {
                var zi = turn % zones.Count;
                turn++;
                if (full[zi])
                {
                    idle++;
                    continue;
                }

                var m = zones[zi].Rect;
                var side = zones[zi].Side;
                var room = side < 0 ? cursor[zi] - m.x - gap / 2 : m.x + m.z - gap / 2 - cursor[zi];
                var g = m.y + gap / 2;
                double width = 0;
                column.Clear();
                while (n + column.Count < pieces.Count)
                {
                    var box = boxes[n + column.Count];
                    if (box.z > room || g + box.w > m.y + m.w - gap / 2) break;
                    column.Add(g);
                    g += box.w + gap;
                    width = math.max(width, box.z);
                }

                if (column.Count == 0)
                {
                    full[zi] = true;
                    idle++;
                    continue;
                }

                idle = 0;
                var x = side < 0 ? cursor[zi] - width / 2 : cursor[zi] + width / 2;
                var slack = m.y + m.w - gap / 2 - (g - gap);
                for (var v = 0; v < column.Count; v++)
                {
                    var box = boxes[n + v];
                    placed.Add(new PackedPiece(pieces[n + v],
                        new double2(x - box.z / 2 - box.x, column[v] + slack / 2 - box.y)));
                }

                n += column.Count;
                cursor[zi] += (side < 0 ? -1 : 1) * (width + gap);
            }

            return n >= pieces.Count ? placed : null;
        }

        /// <summary>
        /// O zoom de casa e onde cada peça fica (HTML: _escolherCasa): o maior zoom, de 1 a ,6, em que as peças cabem
        /// nas faixas livres; com as mesas legíveis e 100 peças de vidro ou mais, aproxima até as peças terem 44 px
        /// na tela e põe as que sobram numa faixa além da tela (ftq_escolherCasa, a mesa grande). Null se nada couber.
        /// </summary>
        public static ScatterHome ChooseHome(IReadOnlyList<TablePiece> pieces, double boardScale, int glassCount,
            bool structure, TableSetup setup, bool glassBoxClosed, bool manualPile)
        {
            var home = ChooseHomeV3(pieces, boardScale, setup, glassBoxClosed, manualPile);
            if (!setup.LegibleTables || structure || pieces.Count == 0 || glassCount < BigTableMinPieces) return home;

            var side = MedianSide(pieces, boardScale);
            if (home != null && side * home.Zoom >= LegibleSide - .5) return home;
            var zh = math.floor(math.min(LegibleMaxZoom, LegibleSide / side) * 100 + .5) / 100;
            if (home != null && zh <= home.Zoom + .02) return home;

            var zones = WorldZones(zh, setup, glassBoxClosed, manualPile);
            int lo = 0, hi = pieces.Count;
            var first = new List<PackedPiece>();
            while (lo < hi)
            {
                var mid = (lo + hi + 1) >> 1;
                var t = Pack(Prefix(pieces, 0, mid), zones, boardScale);
                if (t != null)
                {
                    lo = mid;
                    first = t;
                }
                else hi = mid - 1;
            }

            if (lo >= pieces.Count) return new ScatterHome(zh, first, null);

            var rest = Prefix(pieces, lo, pieces.Count - lo);
            var screen = WorldBounds(zh);
            double margin = 70 / zh, hw = 960 / zh, hh = 540 / zh;
            List<PackedPiece> second = null;
            double used = 0;
            // HTML: for (fa = 1.2; fa <= 2.2 + 1e-6; fa += .1), com a mesma soma acumulada.
            for (var fa = 1.2; fa <= BigFactorMax + 1e-6; fa += .1)
            {
                double ox0 = 960 - hw * fa, ox1 = 960 + hw * fa, oy0 = 540 - hh * fa, oy1 = 540 + hh * fa;
                var outer = new List<ScatterZone>(4);
                AddIfWide(outer, new double4(ox0, oy0, screen.x - margin - ox0, oy1 - oy0), -1);
                AddIfWide(outer, new double4(screen.z + margin, oy0, ox1 - screen.z - margin, oy1 - oy0), 1);
                AddIfWide(outer, new double4(screen.x - margin, oy0, screen.z - screen.x + 2 * margin,
                    screen.y - margin - oy0), 1);
                AddIfWide(outer, new double4(screen.x - margin, screen.w + margin, screen.z - screen.x + 2 * margin,
                    oy1 - screen.w - margin), 1);
                second = Pack(rest, outer, boardScale);
                if (second != null)
                {
                    used = fa;
                    break;
                }
            }

            if (second == null) return home;
            var zl = math.floor(zh / used * 1e4 + .5) / 1e4;
            first.AddRange(second);
            return new ScatterHome(zh, first, zl);
        }

        private static ScatterHome ChooseHomeV3(IReadOnlyList<TablePiece> pieces, double boardScale, TableSetup setup,
            bool glassBoxClosed, bool manualPile)
        {
            // HTML: for (o = 1; o >= .6 − 1e−6; o −= .04), o zoom das zonas acumula a soma; o da casa é arredondado.
            for (var o = 1.0; o >= HomeZoomMin - 1e-6; o -= HomeZoomStep)
            {
                var t = Pack(pieces, WorldZones(o, setup, glassBoxClosed, manualPile), boardScale);
                if (t != null) return new ScatterHome(math.floor(o * 100 + .5) / 100, t, null);
            }

            return null;
        }

        /// <summary>Lado típico das peças na mesa: a mediana de √(largura·altura) da caixa com folga (HTML: ftq_ladoBB).</summary>
        private static double MedianSide(IReadOnlyList<TablePiece> pieces, double boardScale)
        {
            var pad = 4 / boardScale; // HTML: bb = bbBruto com 4/s de cada lado
            var sides = new List<double>(pieces.Count);
            foreach (var p in pieces)
            {
                if (p.IsLead) continue;
                var b = p.Shape.RawBounds;
                sides.Add(math.sqrt((b.z + pad * 2) * (b.w + pad * 2)) * boardScale);
            }

            if (sides.Count == 0) return 100;
            sides.Sort();
            return sides[sides.Count >> 1];
        }

        /// <summary>O que a tela mostra do mundo com zoom <paramref name="zoom"/> centrado: x0, y0, x1, y1 (HTML: ftq_limitesMundo).</summary>
        private static double4 WorldBounds(double zoom) =>
            new double4(960 - 960 / zoom, 540 - 540 / zoom, 960 + 960 / zoom, 540 + 540 / zoom);

        private static void AddIfWide(List<ScatterZone> into, double4 r, int side)
        {
            if (r.z > 40 && r.w > 40) into.Add(new ScatterZone(r, side));
        }

        private static List<TablePiece> Prefix(IReadOnlyList<TablePiece> pieces, int start, int count)
        {
            var list = new List<TablePiece>(count);
            for (var k = 0; k < count; k++) list.Add(pieces[start + k]);
            return list;
        }

        /// <summary>
        /// <paramref name="zone"/> menos o retângulo <paramref name="cut"/>: a faixa de cima, a de baixo, a da esquerda e
        /// a da direita, nessa ordem, todas com o lado da zona (HTML: sr).
        /// </summary>
        private static void Subtract(ScatterZone zone, double4 cut, List<ScatterZone> into)
        {
            var e = zone.Rect;
            if (cut.x >= e.x + e.z || cut.x + cut.z <= e.x || cut.y >= e.y + e.w || cut.y + cut.w <= e.y)
            {
                into.Add(zone);
                return;
            }

            if (cut.y > e.y) into.Add(new ScatterZone(new double4(e.x, e.y, e.z, cut.y - e.y), zone.Side));
            if (cut.y + cut.w < e.y + e.w)
                into.Add(new ScatterZone(new double4(e.x, cut.y + cut.w, e.z, e.y + e.w - cut.y - cut.w), zone.Side));
            double t = math.max(e.y, cut.y), r = math.min(e.y + e.w, cut.y + cut.w);
            if (cut.x > e.x) into.Add(new ScatterZone(new double4(e.x, t, cut.x - e.x, r - t), zone.Side));
            if (cut.x + cut.z < e.x + e.z)
                into.Add(new ScatterZone(new double4(cut.x + cut.z, t, e.x + e.z - cut.x - cut.z, r - t), zone.Side));
        }
    }
}
