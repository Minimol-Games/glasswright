using System.Linq;
using Glasswright.Core.Bench;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D08 · a peça contra a luz (F12; HTML: contra_luz com P e I, ys e ws): segurar Espaço ergue a peça solta sob o
    /// ponteiro, ou a encaixada sob ele; soltar desce; com "alternar em vez de segurar" o segundo toque desce; fora da
    /// montagem não ergue nada. O tamanho e o lugar vêm do ws.
    /// </summary>
    public sealed class TableCloseUpTests
    {
        private static BenchTable Table()
        {
            var glass = HtmlWindows.Get("V04");
            var size = BenchSizeRules.TableSize("classico", 48, false) ?? 0;
            var cut = CutGenerator.Generate(glass, CutKind.Classic, size, HtmlFigures.Set);
            var t = new BenchTable(glass, cut, new TableSetup { Seed = 11, ReducedMotion = true });
            t.FinishMotion();
            return t;
        }

        [Test]
        public void Press_LoosePieceUnderThePointer_RaisesIt_AndReleaseLowersIt()
        {
            var t = Table();
            var loose = t.Pieces.First(p => !p.Placed && !p.IsLead);
            var c = new TableCloseUp();
            c.Press(t, loose, null, true, false);
            Assert.IsTrue(c.Holding);
            Assert.AreSame(loose, c.Piece);
            // HTML: a tecla repetida não troca a peça.
            c.Press(t, null, null, true, false);
            Assert.AreSame(loose, c.Piece);
            c.Release(false);
            Assert.IsFalse(c.Holding);
            Assert.IsNull(c.Piece);
        }

        [Test]
        public void Press_NoLooseHover_RaisesThePlacedPieceUnderThePointer()
        {
            var t = Table();
            var piece = t.Pieces.First(p => !p.IsLead);
            t.PlaceDirect(piece);
            var c = new TableCloseUp();
            // HTML: W encaixada não vale; a encaixada sob o ponteiro (pecaEm com enc e sem chumbo) vale.
            c.Press(t, piece, piece.Target, true, false);
            Assert.AreSame(piece, c.Piece);
        }

        [Test]
        public void Press_OutsideAssembly_HoldsWithoutAPiece()
        {
            var t = Table();
            var c = new TableCloseUp();
            c.Press(t, t.Pieces.First(p => !p.Placed), null, false, false);
            Assert.IsTrue(c.Holding, "HTML: P liga mesmo fora da montagem");
            Assert.IsNull(c.Piece);
        }

        [Test]
        public void Toggle_SecondPressLowers_ReleaseKeeps()
        {
            var t = Table();
            var loose = t.Pieces.First(p => !p.Placed && !p.IsLead);
            var c = new TableCloseUp();
            c.Press(t, loose, null, true, true);
            c.Release(true);
            Assert.AreSame(loose, c.Piece, "HTML: com acesso.alternar, soltar a tecla não desce");
            c.Press(t, loose, null, true, true);
            Assert.IsFalse(c.Holding);
            Assert.IsNull(c.Piece);
        }

        [Test]
        public void Scale_IsTwiceTheZoomOr220PxForTheLongSide()
        {
            // HTML: ws, Z = max(2 · cam.z, 220 / O), O = max(bb.w, bb.h) · s.
            Assert.AreEqual(2.2, TableCloseUp.Scale(100, 1), 1e-12);
            Assert.AreEqual(2.0, TableCloseUp.Scale(200, 1), 1e-12);
            Assert.AreEqual(4.0, TableCloseUp.Scale(100, 2), 1e-12);
            Assert.AreEqual(4.4, TableCloseUp.Scale(50, .5), 1e-12);
        }

        [Test]
        public void Center_KeepsThePieceOnScreen()
        {
            // HTML: ws, Q3 = clamp(mouse.x, w · ,6, 1920 − w · ,6), M3 = clamp(mouse.y, h · ,6, 1080 − h · ,6).
            Assert.AreEqual(new double2(960, 540), TableCloseUp.Center(new double2(960, 540), 200, 100));
            Assert.AreEqual(new double2(120, 60), TableCloseUp.Center(new double2(10, 10), 200, 100));
            Assert.AreEqual(new double2(1800, 1020), TableCloseUp.Center(new double2(1919, 1079), 200, 100));
        }

        [Test]
        public void LabelCenter_BelowThePiece_ClampedLikeTheMagnifierLabel()
        {
            // HTML: ftq_etiquetaClose, y + max(w, h) · ,62 + 34, e ftq_etiqueta presa à tela.
            Assert.AreEqual(new double2(960, 540 + 200 * .62 + 34),
                TableCloseUp.LabelCenter(new double2(960, 540), 200, 100, 100));
            Assert.AreEqual(1040, TableCloseUp.LabelCenter(new double2(960, 1000), 200, 100, 100).y);
            Assert.AreEqual(79, TableCloseUp.LabelCenter(new double2(0, 500), 200, 100, 100).x);
        }
    }
}
