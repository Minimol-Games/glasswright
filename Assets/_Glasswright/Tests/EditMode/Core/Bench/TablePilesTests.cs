using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D08 · os montes do trilho (HTML: mesa.montes, novoMonte, criarMonte, er, guardarEm, tirarDaBandeja, devolver,
    /// devolverTodas, espalharMonte, apagarMonte, fundir, renomear, pintar, mover1).
    /// </summary>
    public sealed class TablePilesTests
    {
        private static BenchTable Table(CutKind kind = CutKind.Classic) =>
            new BenchTable(HtmlWindows.Get("V07"), CutGenerator.Generate(HtmlWindows.Get("V07"), kind, 48),
                new TableSetup { Seed = 11, PieceSeed = 7, ReducedMotion = true });

        private static TableCamera Camera()
        {
            var c = new TableCamera();
            c.Restore(1, 0, 0);
            return c;
        }

        private static TablePiece[] Loose(BenchTable t, int n) =>
            t.Pieces.Where(p => !p.Placed && !p.OffTable && p.Cluster == null).Take(n).ToArray();

        [Test]
        public void Create_NumbersPalettePatterns_AndTakesPiecesOffTheTable()
        {
            var t = Table();
            var piles = t.Piles;
            var a = piles.Create(new TablePiece[0]);
            Assert.AreEqual("m1", a.Id);
            Assert.AreEqual(PileBase.Numbered(1), a.Base);
            Assert.AreEqual("#C9A35A", a.Swatch);
            Assert.AreEqual(0, a.Pattern);

            var p = Loose(t, 1)[0];
            var b = piles.Create(new[] { p });
            Assert.AreEqual("m2", b.Id);
            Assert.AreEqual("#B5654A", b.Swatch, "a cor seguinte da paleta");
            Assert.AreEqual(1, b.Pattern, "o desenho menos usado");
            Assert.AreSame(b, p.Pile);
            Assert.IsTrue(p.OffTable);
            CollectionAssert.DoesNotContain(t.Loose.ToList(), p, "guardada sai da mesa");
            Assert.AreEqual(1, piles.Stored);
            CollectionAssert.AreEqual(new[] { p }, piles.PiecesIn(b));
        }

        [Test]
        public void Create_NumberCountsOnlyNumberedPiles()
        {
            var t = Table();
            var corner = t.Pieces.First(t.IsCorner);
            var c = t.Piles.Create(new[] { corner });
            Assert.AreEqual(PileBaseKind.Corner, c.Base.Kind);
            var n = t.Piles.Create(new TablePiece[0]);
            Assert.AreEqual(PileBase.Numbered(1), n.Base, "o monte dos cantos não conta no N");
        }

        [Test]
        public void Base_BorderLeadAndColor()
        {
            var t = Table();
            var border = t.Pieces.Where(p => !p.IsLead && p.Shape.Border && !t.IsCorner(p)).Take(2).ToArray();
            Assert.AreEqual(PileBaseKind.Border, PileBase.For(t, border, 1).Kind);

            var glass = t.Pieces.Where(p => !p.IsLead && !p.Shape.Border).ToList(); // a borda vence a cor
            var name = PileBase.ColorName(glass[0].Shape.Color);
            var same = glass.Where(p => PileBase.ColorName(p.Shape.Color) == name).Take(3).ToList();
            var other = t.Pieces.First(p => !p.IsLead && PileBase.ColorName(p.Shape.Color) != name);
            Assume.That(same.Count, Is.EqualTo(3));
            var mixed = same.Append(other).ToList(); // 3 de 4 = 75%
            Assert.AreEqual(new PileBase(PileBaseKind.Color, 0, name), PileBase.For(t, mixed, 2));
            mixed.Add(other); // 3 de 5 < 75%
            Assert.AreEqual(PileBase.Numbered(2), PileBase.For(t, mixed, 2));

            var lead = Table(CutKind.Structure);
            var leads = lead.Pieces.Where(p => p.IsLead).Take(2).ToArray();
            Assert.AreEqual(PileBaseKind.Lead, PileBase.For(lead, leads, 1).Kind);
        }

        [TestCase("#3A6FC8", "azul")]
        [TestCase("#C23A4A", "vermelho")]
        [TestCase("#F2C94C", "amarelo")]
        [TestCase("#3E9A5E", "verde")]
        [TestCase("#7D4BB0", "roxo")]
        [TestCase("#F4F2EE", "branco")]
        [TestCase("#DCD6CA", "amarelo")] // o neutro do HTML (x7.neutros) tem saturação ,2
        [TestCase("#8A5A2A", "marrom")]
        [TestCase("#E08A30", "laranja")]
        [TestCase("#2AA8A8", "turquesa")]
        [TestCase("#D070A0", "rosa")]
        [TestCase("#101010", "preto")]
        [TestCase("#808080", "cinza")]
        public void ColorName_ByHueSaturationLight(string hex, string name) =>
            Assert.AreEqual(name, PileBase.ColorName(hex));

        [Test]
        public void Store_LeavesTheCluster_AndALoneMemberToo()
        {
            var t = Table();
            var p = Loose(t, 2);
            p[0].Cluster = 5;
            p[1].Cluster = 5;
            var pile = t.Piles.Create(new TablePiece[0]);
            t.Piles.StoreIn(new[] { p[0] }, pile);
            Assert.IsNull(p[0].Cluster);
            Assert.IsNull(p[1].Cluster, "o bloco de uma peça só acaba");
        }

        [Test]
        public void Take_PutsThePieceBackOnTop()
        {
            var t = Table();
            var p = Loose(t, 1)[0];
            t.Piles.Create(new[] { p });
            var z = t.MaxZ;
            t.Piles.Take(p, new double2(300, 400));
            Assert.IsNull(p.Pile);
            Assert.AreEqual(new double2(300, 400), p.Position);
            Assert.AreEqual(z + 1, p.Z);
        }

        [Test]
        public void ReturnAndReturnAll_BringPiecesBack_PileStays()
        {
            var t = Table();
            var cam = Camera();
            var p = Loose(t, 3);
            var a = t.Piles.Create(new[] { p[0], p[1] });
            var b = t.Piles.Create(new[] { p[2] });
            Assert.AreEqual(2, t.Piles.Return(a, cam));
            Assert.IsNull(p[0].Pile);
            Assert.IsNotNull(p[0].Move, "vai do trilho ao lugar livre");
            Assert.AreEqual(2, t.Piles.All.Count, "o monte fica, vazio");
            Assert.AreEqual(1, t.Piles.ReturnAll(cam));
            Assert.AreEqual(0, t.Piles.Stored);
            Assert.AreEqual(0, t.Piles.Return(b, cam));
        }

        [Test]
        public void Spread_LaysThePileOutInAGrid()
        {
            var t = Table();
            var p = Loose(t, 4);
            var a = t.Piles.Create(p);
            Assert.AreEqual(4, t.Piles.Spread(a, Camera()));
            Assert.IsTrue(p.All(x => x.Pile == null && x.Move != null));
        }

        [Test]
        public void Delete_RemovesThePile_AndReturnsItsPieces()
        {
            var t = Table();
            var p = Loose(t, 2);
            var a = t.Piles.Create(p);
            Assert.AreEqual(2, t.Piles.Delete(a, Camera()));
            Assert.AreEqual(0, t.Piles.All.Count);
            Assert.IsTrue(p.All(x => x.Pile == null));
        }

        [Test]
        public void Merge_MovesPiecesAndDropsTheSource()
        {
            var t = Table();
            var p = Loose(t, 3);
            var a = t.Piles.Create(new[] { p[0] });
            var b = t.Piles.Create(new[] { p[1], p[2] });
            Assert.IsFalse(t.Piles.Merge(a, a));
            Assert.IsTrue(t.Piles.Merge(a, b));
            CollectionAssert.AreEqual(new[] { b }, t.Piles.All);
            Assert.AreSame(b, p[0].Pile);
            Assert.AreEqual(3, t.Piles.PiecesIn(b).Count);
        }

        [Test]
        public void RenamePaintMove()
        {
            var t = Table();
            var a = t.Piles.Create(new TablePiece[0]);
            var b = t.Piles.Create(new TablePiece[0]);
            t.Piles.Rename(a, "   Azuis do céu   ");
            Assert.AreEqual("Azuis do céu", a.Name);
            t.Piles.Rename(a, new string('x', 40));
            Assert.AreEqual(28, a.Name.Length);
            t.Piles.Rename(a, "  ");
            Assert.IsNull(a.Name, "vazio volta ao nome da base");

            t.Piles.Paint(a, TablePiles.Palette[5]);
            Assert.AreEqual("#C77F9A", a.Swatch);

            t.Piles.MoveBy(a, -1);
            CollectionAssert.AreEqual(new[] { a, b }, t.Piles.All, "o primeiro não sobe");
            t.Piles.MoveBy(a, 1);
            CollectionAssert.AreEqual(new[] { b, a }, t.Piles.All);
        }

        [Test]
        public void ReleaseHeld_DropsWithoutSnapping_ForStoring()
        {
            var t = Table();
            var p = Loose(t, 1)[0];
            t.Grab(p, p.Target);
            var held = t.ReleaseHeld();
            CollectionAssert.AreEqual(new[] { p }, held);
            Assert.IsNull(t.Held);
            Assert.IsFalse(p.Placed, "não encaixa mesmo em cima do alvo");
            var pile = t.Piles.Create(held);
            Assert.AreSame(pile, p.Pile);
        }

        [Test]
        public void Respread_And_Selection_IgnoreStoredPieces()
        {
            var t = Table();
            var cam = Camera();
            var p = Loose(t, 2);
            var s = new TableSelection(t);
            s.Toggle(p[0]);
            s.Toggle(p[1]);
            t.Piles.Create(new[] { p[0] });
            s.Prune();
            CollectionAssert.AreEqual(new[] { p[1] }, s.Pieces);
            var before = p[0].Position;
            t.Respread(cam);
            Assert.AreEqual(before, p[0].Position, "o espalhar não mexe na guardada");
            Assert.IsNull(t.PieceAt(before), "nem se pega");
        }
    }
}
