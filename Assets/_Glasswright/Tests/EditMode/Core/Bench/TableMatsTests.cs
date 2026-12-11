using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D08 · os tapetes de feltro dos montes (HTML: estenderTapete, _medidaTapete, _lugarTapete, _semColisao,
    /// _gradeNoTapete, _tirarIntrusos, alca, alcaEm, moverTapete, soltarTapete, arrumarTapete, recolherTapete,
    /// guardarTapete, tirarTapete, tapeteVisivel e as faixas livres sem os tapetes).
    /// </summary>
    public sealed class TableMatsTests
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
            t.Pieces.Where(p => !p.Placed && !p.OffTable && p.Cluster == null && t.Piles.MatOf(p) == null).Take(n)
                .ToArray();

        private static bool Inside(double4 r, double2 p) => p.x >= r.x && p.x <= r.x + r.z && p.y >= r.y && p.y <= r.y + r.w;

        private static bool Overlap(double4 a, double4 b) =>
            a.x < b.x + b.z && b.x < a.x + a.z && a.y < b.y + b.w && b.y < a.y + a.w;

        [Test]
        public void Measure_CellsColumnsAndPadding()
        {
            var t = Table();
            var p = Loose(t, 5);
            var m = t.Piles.MeasureMat(p);
            var biggest = p.Select(q => TableScatter.PieceBox(q, t.BoardScale, double2.zero))
                .Max(b => math.max(b.z, b.w));
            Assert.AreEqual(math.max(40, biggest) + 10, m.Cell, 1e-9);
            Assert.AreEqual(3, m.Columns, "ceil(√(5·1,7)) = 3");
            Assert.AreEqual(18, m.Pad);
            Assert.AreEqual(3 * m.Cell + 36, m.Size.x, 1e-9);
            Assert.AreEqual(2 * m.Cell + 36, m.Size.y, 1e-9);
            Assert.AreEqual(2, t.Piles.MeasureMat(p, 2).Columns, "o limite de colunas");
        }

        [Test]
        public void Extend_LaysTheStoredPiecesOnAMat_InAGrid()
        {
            var t = Table();
            var cam = Camera();
            var p = Loose(t, 5);
            var pile = t.Piles.Create(p);
            Assert.AreEqual(5, t.Piles.ExtendMat(pile, cam));
            Assert.IsNotNull(pile.Mat);
            var mat = pile.Mat.Value;
            Assert.AreEqual(0, t.Piles.Stored, "as peças saem do trilho");
            foreach (var q in p)
            {
                Assert.IsNull(q.Pile);
                Assert.IsTrue(Inside(mat, q.Position));
                Assert.AreSame(pile, t.Piles.MatOf(q));
            }

            CollectionAssert.AreEquivalent(p, t.Piles.PiecesOnMat(pile));
            Assert.AreEqual(5, t.Piles.PiecesOnMats);
            var j = TableLayout.Board;
            Assert.IsFalse(Overlap(mat, new double4(j.x - 18, j.y - 18, j.z + 36, j.w + 36)), "longe do tabuleiro");

            // Cada peça no centro da sua célula, nas colunas que cabem na largura do tapete (a faixa da esquerda só
            // deixa 2).
            var m = t.Piles.MeasureMat(p);
            var cols = (int)math.floor((mat.z - m.Pad * 2) / m.Cell + 1e-6);
            Assert.AreEqual(2, cols);
            var cells = p.Select(q =>
            {
                var b = TableScatter.PieceBox(q, t.BoardScale, q.Position);
                return new int2((int)math.floor((b.x + b.z / 2 - mat.x - m.Pad) / m.Cell),
                    (int)math.floor((b.y + b.w / 2 - mat.y - m.Pad) / m.Cell));
            }).ToList();
            CollectionAssert.AreEquivalent(
                new[] { new int2(0, 0), new int2(1, 0), new int2(0, 1), new int2(1, 1), new int2(0, 2) }, cells);
        }

        [Test]
        public void Extend_Again_AddsTheStoredPieces_AndKeepsTheMat()
        {
            var t = Table();
            var cam = Camera();
            var p = Loose(t, 8);
            var pile = t.Piles.Create(p.Take(3).ToList());
            t.Piles.ExtendMat(pile, cam);
            var before = pile.Mat.Value;
            t.Piles.StoreIn(p.Skip(3).ToList(), pile);
            Assert.AreEqual(5, t.Piles.ExtendMat(pile, cam), "devolve só as que estavam guardadas");
            Assert.AreEqual(8, t.Piles.PiecesOnMat(pile).Count);
            Assert.GreaterOrEqual(pile.Mat.Value.z, before.z, "a largura não encolhe");
            Assert.AreEqual(0, t.Piles.ExtendMat(t.Piles.Create(new TablePiece[0]), cam), "monte vazio não estende");
        }

        [Test]
        public void Extend_PushesOtherPiecesOffTheMat()
        {
            var t = Table();
            var cam = Camera();
            var p = Loose(t, 4);
            var pile = t.Piles.Create(p);
            // Uma intrusa onde o tapete vai cair: estende uma vez, recolhe ao trilho e põe uma solta no lugar.
            t.Piles.ExtendMat(pile, cam);
            var mat = pile.Mat.Value;
            t.Piles.StoreMat(pile);
            var intruder = Loose(t, 1)[0];
            intruder.Position = new double2(mat.x + mat.z / 2, mat.y + mat.w / 2);
            t.Piles.ExtendMat(pile, cam);
            var b = TableScatter.PieceBox(intruder, t.BoardScale, intruder.Position);
            var m = pile.Mat.Value;
            Assert.IsFalse(b.x < m.x + m.z + 6 && b.x + b.z > m.x - 6 && b.y < m.y + m.w + 6 && b.y + b.w > m.y - 40,
                "a intrusa saiu de cima do tapete");
        }

        [Test]
        public void Mats_DoNotOverlapEachOther()
        {
            var t = Table();
            var cam = Camera();
            var a = t.Piles.Create(Loose(t, 4));
            t.Piles.ExtendMat(a, cam);
            var b = t.Piles.Create(Loose(t, 4));
            t.Piles.ExtendMat(b, cam);
            var ra = a.Mat.Value;
            var rb = b.Mat.Value;
            Assert.IsFalse(Overlap(new double4(ra.x - 14, ra.y - 46, ra.z + 28, ra.w + 60), rb), "a folga da aba");
        }

        [Test]
        public void Handle_AndHandleAt()
        {
            var t = Table();
            var cam = Camera();
            var pile = t.Piles.Create(Loose(t, 6));
            t.Piles.ExtendMat(pile, cam);
            var m = pile.Mat.Value;
            var h = t.Piles.Handle(pile, 1);
            Assert.AreEqual(new double4(m.x + 12, m.y - 32 + 3, math.max(80, math.min(m.z - 24, 172)), 32), h,
                "sem medida, o nome vale 110 px");
            pile.HandleLabelWidth = 50;
            Assert.AreEqual(math.max(80, math.min(m.z - 24, 112)), t.Piles.Handle(pile, 1).z);
            var h2 = t.Piles.Handle(pile, 2);
            Assert.AreEqual(16, h2.w, 1e-9, "a aba tem 32 px de tela");
            Assert.AreSame(pile, t.Piles.HandleAt(new double2(h.x + 5, h.y + 5), 1));
            Assert.AreSame(pile, t.Piles.HandleAt(new double2(h.x + 5, h.y + h.w + 3), 1), "4 px de folga embaixo");
            Assert.IsNull(t.Piles.HandleAt(new double2(h.x - 5, h.y + 5), 1));
        }

        [Test]
        public void MoveAndDrop_CarryThePieces_AndStayOffTheBoard()
        {
            var t = Table();
            var cam = Camera();
            var p = Loose(t, 4);
            var pile = t.Piles.Create(p);
            t.Piles.ExtendMat(pile, cam);
            var members = t.Piles.PiecesOnMat(pile);
            var before = members.Select(q => q.Position).ToList();
            var m0 = pile.Mat.Value;
            t.Piles.MoveMat(pile, new double2(30, 40), members);
            Assert.AreEqual(m0.xy + new double2(30, 40), pile.Mat.Value.xy);
            for (var k = 0; k < members.Count; k++)
                Assert.AreEqual(before[k] + new double2(30, 40), members[k].Position);

            // Solto em cima do tabuleiro, o tapete sai para o lado mais perto, com as peças.
            var j = TableLayout.Board;
            var to = new double2(j.x + 40, j.y + 40) - pile.Mat.Value.xy;
            t.Piles.MoveMat(pile, to, members);
            t.Piles.DropMat(pile, members, cam);
            var m = pile.Mat.Value;
            var c = new double4(j.x - 18, j.y - 18, j.z + 36, j.w + 36);
            Assert.IsFalse(m.x < c.x + c.z && c.x < m.x + m.z && m.y - 34 < c.y + c.w && c.y < m.y + m.w,
                "a aba também fica fora do tabuleiro (HTML: _semColisao)");
            foreach (var q in members) Assert.IsTrue(Inside(m, q.Position), "as peças foram junto");
        }

        [Test]
        public void Tidy_And_Gather()
        {
            var t = Table();
            var cam = Camera();
            var p = Loose(t, 6);
            var pile = t.Piles.Create(p);
            t.Piles.ExtendMat(pile, cam);
            var m = pile.Mat.Value;
            // Bagunça dentro do tapete.
            for (var k = 0; k < p.Length; k++) p[k].Position = new double2(m.x + 20 + k * 3, m.y + 20 + k * 2);
            Assert.AreEqual(6, t.Piles.TidyMat(pile, cam));
            var cells = p.Select(q => q.Position).Distinct().Count();
            Assert.AreEqual(6, cells, "cada uma na sua célula");

            var cell = t.Piles.MeasureMat(p).Cell;
            Assert.AreEqual(6, t.Piles.GatherMat(pile));
            var g = pile.Mat.Value;
            var side = math.max(200, cell * 2.4);
            Assert.LessOrEqual(g.z, side + 1e-9);
            Assert.LessOrEqual(g.w, side + 1e-9);
            foreach (var q in p) Assert.IsTrue(Inside(g, q.Position), "o monte fica no tapete");
        }

        [Test]
        public void StoreMat_PutsThePiecesBack_AndRemovesTheMat()
        {
            var t = Table();
            var cam = Camera();
            var p = Loose(t, 3);
            var pile = t.Piles.Create(p);
            t.Piles.ExtendMat(pile, cam);
            Assert.AreEqual(3, t.Piles.StoreMat(pile));
            Assert.IsNull(pile.Mat);
            Assert.AreEqual(3, t.Piles.PiecesIn(pile).Count);
        }

        [Test]
        public void RemoveMat_LeavesThePieces_AndDropsAnEmptyPile()
        {
            var t = Table();
            var cam = Camera();
            var p = Loose(t, 4);
            var pile = t.Piles.Create(p);
            t.Piles.ExtendMat(pile, cam);
            Assert.AreEqual(4, t.Piles.RemoveMat(pile));
            Assert.IsNull(pile.Mat);
            CollectionAssert.DoesNotContain(t.Piles.All.ToList(), pile, "sem peças guardadas, o monte sai");
            Assert.IsTrue(p.All(q => q.Pile == null && !q.OffTable));

            var other = t.Piles.Create(Loose(t, 3));
            t.Piles.ExtendMat(other, cam);
            t.Piles.StoreIn(Loose(t, 1), other);
            t.Piles.RemoveMat(other);
            CollectionAssert.Contains(t.Piles.All.ToList(), other, "com peças guardadas, o monte fica");
        }

        [Test]
        public void MergeAndDelete_WithAMat()
        {
            var t = Table();
            var cam = Camera();
            var a = t.Piles.Create(Loose(t, 3));
            t.Piles.ExtendMat(a, cam);
            var onA = t.Piles.PiecesOnMat(a).ToList();
            var b = t.Piles.Create(Loose(t, 2));
            Assert.IsTrue(t.Piles.Merge(a, b));
            Assert.AreEqual(5, t.Piles.PiecesIn(b).Count, "as do tapete também vão");

            var c = t.Piles.Create(Loose(t, 2));
            t.Piles.ExtendMat(c, cam);
            var onC = t.Piles.PiecesOnMat(c).ToList();
            t.Piles.Delete(c, cam);
            Assert.IsTrue(onC.All(q => q.Pile == null && !q.OffTable), "desfazer o monte deixa as do tapete na mesa");
            Assert.IsNull(t.Piles.MatOf(onC[0]));
            Assert.AreEqual(0, onA.Count(q => q.Pile == null));
        }

        [Test]
        public void GatherRespreadAndClusters_IgnoreMatPieces_AndZonesAvoidMats()
        {
            var t = Table();
            var cam = Camera();
            var p = Loose(t, 4);
            var pile = t.Piles.Create(p);
            t.Piles.ExtendMat(pile, cam);
            var at = p.Select(q => q.Position).ToList();
            t.Gather(cam);
            CollectionAssert.AreEqual(at, p.Select(q => q.Position).ToList(), "o juntar não mexe no tapete");
            t.Respread(cam);
            CollectionAssert.AreEqual(at, p.Select(q => q.Position).ToList(), "o espalhar não mexe no tapete");

            var m = pile.Mat.Value;
            var blocked = new double4(m.x - 10, m.y - 10 - 32, m.z + 20, m.w + 20 + 32);
            foreach (var z in t.CameraZones(cam))
                Assert.IsFalse(Overlap(z.Rect, new double4(blocked.x + 1, blocked.y + 1, blocked.z - 2, blocked.w - 2)),
                    $"a faixa {z.Rect} cobre o tapete {m}");
        }

        [Test]
        public void Visible_WhenTheMatIsOnScreen()
        {
            var t = Table();
            var cam = Camera();
            var pile = t.Piles.Create(Loose(t, 3));
            t.Piles.ExtendMat(pile, cam);
            Assert.IsTrue(t.Piles.MatVisible(pile, cam));
            t.Piles.MoveMat(pile, new double2(3000, 0), t.Piles.PiecesOnMat(pile));
            Assert.IsFalse(t.Piles.MatVisible(pile, cam));
            Assert.IsTrue(t.Piles.MatVisible(t.Piles.Create(new TablePiece[0]), cam), "sem tapete, visível");
        }
    }
}
