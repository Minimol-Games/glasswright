using System.Linq;
using Glasswright.Core.Bench;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D13 · a abertura da caixa de vidros do corte de estrutura: a rede de chumbo fecha, o brilho da rede corre 1,5 s
    /// (redeBrilho), a caixa abre em ,6 s (caixaAberta) e o vidro se espalha (HTML: _checarMarcos e o passo da mesa).
    /// </summary>
    public sealed class BenchTableGlassBoxTests
    {
        private static BenchTable StructureTable(out TableCamera camera)
        {
            var glass = HtmlWindows.Get("V05");
            var cut = CutGenerator.Generate(glass, CutKind.Structure, 48);
            camera = new TableCamera();
            return new BenchTable(glass, cut, new TableSetup { Seed = 11, Rotation = true, Flips = true,
                ReducedMotion = true });
        }

        private static void PlaceLead(BenchTable table, int skip = 0)
        {
            foreach (var p in table.Pieces.Where(p => p.IsLead).Skip(skip))
            {
                while (p.Rotation != 0) table.Rotate(p);
                table.MoveTo(p, p.Target);
                Assert.IsTrue(table.TrySnap(p), "a tira encaixa");
            }
        }

        [Test]
        public void NetworkShine_BeforeTheNetworkCloses_NotStarted()
        {
            var table = StructureTable(out var camera);
            PlaceLead(table, 1);
            Assert.AreEqual(-1, table.NetworkShine);
            table.AdvanceGlassBox(5, camera);
            Assert.AreEqual(0, table.GlassBoxOpen);
        }

        [Test]
        public void PlaceLastStrip_StartsTheNetworkShine()
        {
            var table = StructureTable(out _);
            var closed = 0;
            table.NetworkClosed += () => closed++;
            PlaceLead(table);
            Assert.AreEqual(0, table.NetworkShine);
            Assert.AreEqual(1, closed);
            Assert.AreEqual(0, table.GlassBoxOpen);
        }

        [Test]
        public void AdvanceGlassBox_ShineThenOpening_LikeTheHtmlStep()
        {
            var table = StructureTable(out var camera);
            PlaceLead(table);
            var opened = 0;
            table.GlassBoxOpened += () => opened++;
            table.AdvanceGlassBox(.75, camera);
            table.AdvanceGlassBox(.375, camera);
            Assert.AreEqual(.75, table.NetworkShine, 1e-12);
            Assert.AreEqual(0, table.GlassBoxOpen);
            // HTML: o passo que leva o brilho a 1 já começa a abrir com o mesmo dt.
            table.AdvanceGlassBox(.375, camera);
            Assert.AreEqual(1, table.NetworkShine, 1e-12);
            Assert.AreEqual(.625, table.GlassBoxOpen, 1e-12);
            Assert.AreEqual(0, opened);
            Assert.IsTrue(table.Pieces.Where(p => !p.IsLead).All(p => InBox(p.Position)), "o vidro ainda na caixa");
            table.AdvanceGlassBox(.3, camera);
            Assert.AreEqual(1, table.GlassBoxOpen);
            Assert.AreEqual(1, opened);
            Assert.IsFalse(table.Pieces.Where(p => !p.IsLead).All(p => InBox(p.Position)), "o vidro se espalhou");
            table.AdvanceGlassBox(1, camera);
            Assert.AreEqual(1, opened, "abre uma vez só");
        }

        private static bool InBox(Unity.Mathematics.double2 p) =>
            p.x >= GlassBox.Rect.x && p.x <= GlassBox.Rect.x + GlassBox.Rect.z && p.y >= GlassBox.Rect.y &&
            p.y <= GlassBox.Rect.y + GlassBox.Rect.w;
    }
}
