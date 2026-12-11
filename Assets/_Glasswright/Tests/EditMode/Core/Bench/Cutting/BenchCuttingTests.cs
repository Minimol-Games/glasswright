using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cutting;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench.Cutting
{
    /// <summary>
    /// D02 · a mesa de corte na bancada (HTML: o gancho de Ftq.porQuadro em T06, gw10_ativo, concluir e gw10_montes):
    /// quando abre, que moldes leva, o que vai para a encomenda e os montes por cor nas laterais.
    /// </summary>
    public sealed class BenchCuttingTests
    {
        private static (StainedGlass glass, BenchCut cut, BenchTable table) Table(int partial = 0, int dirty = 0)
        {
            var glass = HtmlWindows.Get("V01");
            var cut = CutGenerator.Generate(glass, CutKind.Lead, 48);
            var table = new BenchTable(glass, cut, new TableSetup
            {
                Seed = 11, PieceSeed = 7, PartialPercent = partial, DirtyCount = dirty, ReducedMotion = true,
            });
            return (glass, cut, table);
        }

        [Test]
        public void Applies_OnlyV10DrawingsInTheLeadCut()
        {
            var v01 = HtmlWindows.Get("V01");
            Assert.IsTrue(BenchCutting.Applies(v01, CutKind.Lead));
            Assert.IsFalse(BenchCutting.Applies(v01, CutKind.Classic));
            var plain = HtmlWindows.Ids.Select(HtmlWindows.Get).First(g => !g.OnePiecePerRegion);
            Assert.IsFalse(BenchCutting.Applies(plain, CutKind.Lead));
        }

        [Test]
        public void Patterns_GlassNotFixedNorDirty_WithFamilyAreaAndRawBounds()
        {
            var (_, cut, table) = Table(partial: 30, dirty: 3);
            var patterns = BenchCutting.Patterns(table, cut.Pieces);
            var expected = table.Pieces.Where(p => !p.IsLead && !p.Fixed && !p.Dirty).ToList();
            Assert.Greater(table.Pieces.Count(p => p.Fixed), 0, "o restauro parcial fixa algumas");
            Assert.AreEqual(expected.Count, patterns.Count);
            for (var i = 0; i < expected.Count; i++)
            {
                var p = expected[i];
                Assert.AreEqual(p.Shape.SourceIndex, patterns[i].Piece);
                Assert.AreEqual(cut.Pieces[p.Shape.SourceIndex].Traits.Family, patterns[i].Family);
                Assert.AreEqual(p.Shape.Area, patterns[i].Area);
                Assert.AreEqual(p.Shape.RawBounds, patterns[i].Bounds);
            }
            Assert.AreEqual(3, BenchCutting.FromClient(table), "as sujas vieram do cliente (HTML: daCasa)");
        }

        [Test]
        public void Start_NotCut_OpensTheTable()
        {
            var (_, _, table) = Table();
            var record = new BenchOrderRecord();
            Assert.AreEqual(CuttingStart.Open, BenchCutting.Start(record, table, false));
            Assert.IsFalse(record.CutDone);
        }

        [Test]
        public void Start_AlreadyCut_DoesNothing()
        {
            var (_, _, table) = Table();
            var record = new BenchOrderRecord { CutDone = true };
            Assert.AreEqual(CuttingStart.None, BenchCutting.Start(record, table, false));
        }

        [Test]
        public void Start_PiecesAlreadySet_MarksCutWithoutOpening()
        {
            // HTML: m.pecas.some(p => p.enc && !p.fixa) → E.cortado = true.
            var (_, _, table) = Table();
            table.PlaceDirect(table.Pieces.First(p => !p.IsLead));
            var record = new BenchOrderRecord();
            Assert.AreEqual(CuttingStart.None, BenchCutting.Start(record, table, false));
            Assert.IsTrue(record.CutDone);
        }

        [Test]
        public void Start_TheHouseCuts_MarksCutKeepsSheetsAndPiles()
        {
            // HTML: oficio.corte "automatica": E.cortado = true, E.folhas = E.folhas || {}, gw10_montes.
            var (_, _, table) = Table();
            var record = new BenchOrderRecord();
            record.Sheets[ColorFamily.Reds] = 2;
            Assert.AreEqual(CuttingStart.Piles, BenchCutting.Start(record, table, true));
            Assert.IsTrue(record.CutDone);
            Assert.AreEqual(2, record.Sheets[ColorFamily.Reds]);
        }

        [Test]
        public void Finish_SavesTheSheetsOfEveryFamilyAndCut()
        {
            var (_, cut, table) = Table();
            var cutting = new CuttingTable(BenchCutting.Patterns(table, cut.Pieces), null, true);
            cutting.Choose(2);
            cutting.HouseCut();
            var record = new BenchOrderRecord();
            BenchCutting.Finish(record, cutting);
            Assert.IsTrue(record.CutDone);
            CollectionAssert.AreEquivalent(cutting.Families, record.Sheets.Keys);
            Assert.AreEqual(2, record.Sheets[cutting.Families[0]]);
            Assert.IsTrue(cutting.Families.Skip(1).All(f => record.Sheets[f] == 0));
        }

        [Test]
        public void LayoutCutPiles_EachFamilyGoesToItsPileOnItsSide()
        {
            var (_, cut, table) = Table();
            var camera = new TableCamera();
            table.LayoutCutPiles(camera, cut.Pieces);
            table.FinishMotion();
            var loose = table.Pieces.Where(p => !p.IsLead && !p.Placed && !p.Hidden).ToList();
            var areas = SheetOptions.FamilyOrder
                .Select(f => (f, loose.Where(p => cut.Pieces[p.Shape.SourceIndex].Traits.Family == f)
                    .Sum(p => p.Shape.Area)))
                .Where(a => a.Item2 > 0).ToList();
            var piles = CutPiles.Arrange(areas);
            Assert.Greater(piles.Count, 1);
            foreach (var p in loose)
            {
                var pile = piles.Single(z => z.Family == cut.Pieces[p.Shape.SourceIndex].Traits.Family);
                var screen = camera.WorldToScreen(p.Position);
                // O centro da peça fica na faixa do monte, com a folga de meia peça (HTML: _layout, grade de 10 px).
                var half = math.max(p.Shape.RawBounds.z, p.Shape.RawBounds.w) * table.BoardScale / 2 + 20;
                Assert.That(screen.x, Is.InRange(pile.Rect.x - half, pile.Rect.z + half), $"x da peça {p.Shape.Index}");
                Assert.That(screen.y, Is.InRange(pile.Rect.y - half, pile.Rect.w + half), $"y da peça {p.Shape.Index}");
            }
        }
    }
}
