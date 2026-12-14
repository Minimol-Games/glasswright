using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D08 · a referência da mesa (HTML: E, refModo, b2, C5, gwRCr): o modo da opção à vista ao abrir, a ferramenta
    /// que esconde e mostra, o botão e o canto, e o desenho no cartão.
    /// </summary>
    public sealed class TableReferenceTests
    {
        [Test]
        public void New_ShowsTheOptionMode()
        {
            var r = new TableReference(ReferenceMode.Window);
            Assert.AreEqual(ReferenceMode.Window, r.Shown);
            Assert.IsTrue(r.WindowOpen);
            Assert.IsFalse(r.OnBoard);
            Assert.IsTrue(r.Pressed);
            Assert.IsTrue(new TableReference(ReferenceMode.Table).OnBoard);
        }

        [Test]
        public void Toggle_HidesAndShowsTheOptionMode()
        {
            var r = new TableReference(ReferenceMode.Table);
            Assert.IsTrue(r.Toggle());
            Assert.AreEqual(ReferenceMode.Off, r.Shown);
            Assert.IsFalse(r.Pressed);
            Assert.IsTrue(r.ButtonVisible, "o botão fica para mostrar de novo");
            Assert.IsTrue(r.Toggle());
            Assert.AreEqual(ReferenceMode.Table, r.Shown);
        }

        [Test]
        public void Toggle_OptionOff_DoesNothing()
        {
            var r = new TableReference(ReferenceMode.Off);
            Assert.IsFalse(r.Toggle());
            Assert.AreEqual(ReferenceMode.Off, r.Shown);
            Assert.IsFalse(r.ButtonVisible);
            Assert.IsFalse(r.CornerVisible(true));
        }

        [Test]
        public void SetOption_ShowsTheNewMode_AndOffHidesTheButton()
        {
            var r = new TableReference(ReferenceMode.Window);
            r.Toggle();
            r.SetOption(ReferenceMode.Table);
            Assert.AreEqual(ReferenceMode.Table, r.Shown);
            r.SetOption(ReferenceMode.Off);
            Assert.AreEqual(ReferenceMode.Off, r.Shown);
            Assert.IsFalse(r.ButtonVisible);
        }

        [Test]
        public void Corner_OnlyWhileAssembling_FrameWhenTheCardIsClosed()
        {
            var r = new TableReference(ReferenceMode.Window);
            Assert.IsFalse(r.CornerVisible(false), "fora da montagem não há canto");
            Assert.IsTrue(r.CornerVisible(true));
            Assert.IsTrue(r.CardVisible(true));
            Assert.IsFalse(r.CardVisible(false));
            Assert.IsFalse(r.CornerFrame(true), "o cartão aberto cobre a moldura");
            r.Toggle();
            Assert.IsTrue(r.CornerFrame(true));
            Assert.IsFalse(r.CardVisible(true));

            var t = new TableReference(ReferenceMode.Table);
            t.Toggle();
            Assert.IsTrue(t.CornerVisible(true), "a legenda fica no modo da mesa");
            Assert.IsFalse(t.CornerFrame(true), "sem moldura no modo da mesa");
        }

        [Test]
        public void HasTemplate_OnlyLeadAndStructure()
        {
            Assert.IsTrue(TableReference.HasTemplate(CutKind.Lead));
            Assert.IsTrue(TableReference.HasTemplate(CutKind.Structure));
            Assert.IsFalse(TableReference.HasTemplate(CutKind.Classic));
            Assert.IsFalse(TableReference.HasTemplate(CutKind.Radial));
        }

        [Test]
        public void ThumbRect_FitsCentred_AndSqueezedToTheShownWidth()
        {
            // HTML: Z = min(276 / W, 156 / H); 600 × 600 → Z = ,26, desenho de 156 × 156 no canvas de 300 × 172.
            Assert.AreEqual(.26, TableReference.ThumbScale(600, 600), 1e-12);
            var r = TableReference.ThumbRect(600, 600);
            var sx = 276.0 / 300;
            Assert.AreEqual(72 * sx, r.x, 1e-9);
            Assert.AreEqual(8, r.y, 1e-9);
            Assert.AreEqual(156 * sx, r.z, 1e-9);
            Assert.AreEqual(156, r.w, 1e-9);
            // Largo: 1380 × 300 → Z = ,2 pela largura.
            var w = TableReference.ThumbRect(1380, 300);
            Assert.AreEqual(12 * sx, w.x, 1e-9);
            Assert.AreEqual(56, w.y, 1e-9);
            Assert.AreEqual(math.round(276 * sx * 1e6), math.round(w.z * 1e6));
        }
    
        [Test]
        public void BenchTable_WindowOption_PiecesAvoidTheCorner_UntilHidden()
        {
            var glass = HtmlWindows.Get("V07");
            var t = new BenchTable(glass, CutGenerator.Generate(glass, CutKind.Classic, 48),
                new TableSetup { Seed = 11, PieceSeed = 7, ReducedMotion = true, Reference = ReferenceMode.Window });
            Assert.IsTrue(t.Reference.WindowOpen);
            Assert.IsTrue(t.Setup.ReferenceWindow, "HTML: _areasEvitar com o cartão aberto");
            Assert.IsTrue(t.ToggleReference());
            Assert.IsFalse(t.Setup.ReferenceWindow);
            Assert.IsTrue(t.ToggleReference());
            Assert.IsTrue(t.Setup.ReferenceWindow);

            var off = new BenchTable(glass, CutGenerator.Generate(glass, CutKind.Classic, 48),
                new TableSetup { Seed = 11, PieceSeed = 7, ReducedMotion = true });
            Assert.IsFalse(off.ToggleReference());
            Assert.IsFalse(off.Setup.ReferenceWindow);
        }
    }
}
