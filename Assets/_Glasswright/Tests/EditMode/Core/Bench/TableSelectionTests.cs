using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D08 · a seleção de peças da mesa (HTML: mesa.selecao): Shift/Ctrl + clique alterna a peça e o bloco dela
    /// (ftq_alternarSelecao), o retângulo e o laço pegam as soltas destravadas (A6 com G e t2), o gatilho pinta (es),
    /// pegar uma selecionada leva o grupo (Q7 com ftq_expandirBloco), e "Espalhar aqui"/"Juntar aqui" (espalharEm,
    /// juntarEm) arrumam o grupo em volta do centro dele.
    /// </summary>
    public sealed class TableSelectionTests
    {
        private static BenchTable Table() =>
            new BenchTable(HtmlWindows.Get("V07"), CutGenerator.Generate(HtmlWindows.Get("V07"), CutKind.Classic, 48),
                new TableSetup { Seed = 11, PieceSeed = 7, ReducedMotion = true });

        private static TableCamera Camera()
        {
            var c = new TableCamera();
            c.Restore(1, 0, 0);
            return c;
        }

        private static TablePiece[] Loose(BenchTable t, int n) =>
            t.Pieces.Where(p => !p.Placed && !p.Hidden && p.Cluster == null).Take(n).ToArray();

        [Test]
        public void Toggle_TwiceRemoves_AndTakesTheCluster()
        {
            var t = Table();
            var s = new TableSelection(t);
            var p = Loose(t, 3);
            s.Toggle(p[0]);
            Assert.IsTrue(s.Contains(p[0]));
            s.Toggle(p[0]);
            Assert.AreEqual(0, s.Count);

            p[1].Cluster = 9;
            p[2].Cluster = 9;
            s.Toggle(p[1]);
            CollectionAssert.AreEquivalent(new[] { p[1], p[2] }, s.Pieces, "o bloco entra junto");
            s.Toggle(p[2]);
            Assert.AreEqual(0, s.Count);
        }

        [Test]
        public void SelectBox_TakesUnlockedLooseCentersInside()
        {
            var t = Table();
            var cam = Camera();
            var s = new TableSelection(t);
            var p = Loose(t, 4);
            p[0].Position = new double2(100, 100);
            p[1].Position = new double2(150, 180);
            p[2].Position = new double2(400, 400);
            p[3].Position = new double2(120, 120);
            t.ToggleFilter(TableFilter.Lead);
            var lockedInside = t.IsLocked(p[3]);
            s.SelectBox(new double2(160, 200), new double2(90, 90), cam);
            Assert.IsTrue(s.Contains(p[0]) == !t.IsLocked(p[0]));
            Assert.IsFalse(s.Contains(p[2]));
            Assert.AreEqual(!lockedInside, s.Contains(p[3]));
            Assert.IsTrue(s.Pieces.All(x => !t.IsLocked(x)));
        }

        [Test]
        public void SelectLasso_UsesTheScreenPolygon_NeedsThreePoints()
        {
            var t = Table();
            var cam = Camera();
            var s = new TableSelection(t);
            foreach (var x in t.Pieces.Where(x => !x.Placed)) x.Position = new double2(-500, -500);
            var p = Loose(t, 2);
            p[0].Position = new double2(100, 100);
            p[1].Position = new double2(190, 110);
            s.SelectLasso(new[] { new double2(50, 50), new double2(150, 50) }, cam);
            Assert.AreEqual(0, s.Count, "laço de dois pontos não seleciona");
            // Um triângulo que cobre o primeiro e não o segundo.
            s.SelectLasso(new[] { new double2(50, 50), new double2(170, 60), new double2(60, 170) }, cam);
            CollectionAssert.AreEqual(new[] { p[0] }, s.Pieces);
        }

        [Test]
        public void Paint_AddsOnce_ReturnsWhetherNew()
        {
            var t = Table();
            var s = new TableSelection(t);
            var p = Loose(t, 1)[0];
            Assert.IsTrue(s.Paint(p));
            Assert.IsFalse(s.Paint(p));
            Assert.IsFalse(s.Paint(null));
            Assert.AreEqual(1, s.Count);
        }

        [Test]
        public void Prune_DropsPlacedHiddenAndLocked()
        {
            var t = Table();
            var s = new TableSelection(t);
            var p = Loose(t, 3);
            foreach (var x in p) s.Paint(x);
            p[0].Hidden = true;
            t.FinishMotion();
            s.Prune();
            Assert.IsFalse(s.Contains(p[0]));
            t.ToggleFilter(TableFilter.Lead);
            s.Prune();
            Assert.IsTrue(s.Pieces.All(x => !t.IsLocked(x)));
        }

        [Test]
        public void ToGrab_SelectedPieceInGroup_TakesTheGroup_OtherwiseClears()
        {
            var t = Table();
            var s = new TableSelection(t);
            var p = Loose(t, 4);
            s.Paint(p[0]);
            s.Paint(p[1]);
            p[2].Cluster = 5;
            p[3].Cluster = 5;
            s.Paint(p[2]);
            var group = s.ToGrab(p[1]);
            Assert.AreEqual(p[1], group[0], "a pega vem primeiro");
            CollectionAssert.AreEquivalent(new[] { p[0], p[1], p[2], p[3] }, group, "com o resto do bloco");
            Assert.AreEqual(3, s.Count, "a seleção fica");

            var other = t.Pieces.First(x => !x.Placed && !x.Hidden && x.Cluster == null && !s.Contains(x));
            CollectionAssert.AreEqual(new[] { other }, s.ToGrab(other));
            Assert.AreEqual(0, s.Count, "pegar outra limpa a seleção");
        }

        [Test]
        public void GrabGroup_MovesTogether()
        {
            var t = Table();
            var cam = Camera();
            var p = Loose(t, 3);
            p[0].Position = new double2(300, 300);
            p[1].Position = new double2(340, 310);
            p[2].Position = new double2(320, 360);
            t.Grab(p[0], p, new double2(300, 300));
            CollectionAssert.AreEquivalent(p, t.HeldPieces);
            t.Drag(new double2(400, 400), cam);
            Assert.AreEqual(new double2(400, 400), p[0].Position);
            Assert.AreEqual(new double2(440, 410), p[1].Position);
            Assert.AreEqual(new double2(420, 460), p[2].Position);
        }

        [Test]
        public void SpreadHere_GridAroundTheCenter_OffTheBoard()
        {
            var t = Table();
            var s = new TableSelection(t);
            var p = Loose(t, 5);
            for (var i = 0; i < p.Length; i++) p[i].Position = new double2(200 + i * 10, 500);
            foreach (var x in p) s.Paint(x);
            var center = s.Center;
            Assert.AreEqual(new double2(220, 500), center);
            s.SpreadHere();
            t.FinishMotion();
            // HTML: espalharEm, colunas = round(√(n·1,2)), célula = maior lado + 16, cada peça centrada na célula.
            var r = p.Max(x =>
            {
                var b = TableScatter.PieceBox(x, t.BoardScale, double2.zero);
                return math.max(b.z, b.w);
            }) + 16;
            var cols = (int)math.floor(math.sqrt(5 * 1.2) + .5);
            var rows = (5 + cols - 1) / cols;
            var x0 = center.x - cols * r / 2;
            var y0 = center.y - rows * r / 2;
            var board = TableLayout.Board;
            Assert.IsFalse(x0 < board.x + board.z && x0 + cols * r > board.x, "longe do tabuleiro, fica no lugar");
            for (var i = 0; i < p.Length; i++)
            {
                var b = TableScatter.PieceBox(p[i], t.BoardScale, p[i].Position);
                Assert.AreEqual(x0 + i % cols * r + r / 2, b.x + b.z / 2, 1e-6);
                Assert.AreEqual(y0 + i / cols * r + r / 2, b.y + b.w / 2, 1e-6);
            }
        }

        [Test]
        public void SpreadHere_OverTheBoard_SlidesToTheNearerSide()
        {
            var t = Table();
            var s = new TableSelection(t);
            var p = Loose(t, 4);
            var board = TableLayout.Board;
            foreach (var x in p)
            {
                x.Position = new double2(board.x + 60, board.y + 300);
                s.Paint(x);
            }
            s.SpreadHere();
            t.FinishMotion();
            foreach (var x in p)
            {
                var b = TableScatter.PieceBox(x, t.BoardScale, x.Position);
                Assert.Less(b.x + b.z, board.x + 1e-6, "foi para a esquerda, o lado mais perto");
            }
        }

        [Test]
        public void GatherHere_WithinFortyOfTheCenter()
        {
            var t = Table();
            var s = new TableSelection(t);
            var p = Loose(t, 6);
            for (var i = 0; i < p.Length; i++)
            {
                p[i].Position = new double2(100 + i * 30, 600 + i * 20);
                s.Paint(p[i]);
            }
            var c = s.Center;
            s.GatherHere();
            t.FinishMotion();
            foreach (var x in p)
            {
                Assert.That(x.Position.x, Is.InRange(c.x - 40, c.x + 40));
                Assert.That(x.Position.y, Is.InRange(c.y - 52, c.y + 52));
            }
        }
    }
}
