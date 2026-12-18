using System.Linq;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Bench.Tools;
using Glasswright.Core.State;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench.Tools
{
    /// <summary>
    /// D10 · as ferramentas que a Ada apresenta na mesa, uma a uma (HTML: ftxA, ftxA_FILA, ftxQ, ftxTut, ftxA_prox,
    /// ftxA_retomar, ftxA_usou, ftxA_vis, ftxA_disp, ftxA_pronto, na, is).
    /// </summary>
    public sealed class ToolIntroTests
    {
        private static readonly ToolIntroMoment Assemble = new ToolIntroMoment(BenchStage.Assemble, 0);
        private static readonly ToolIntroMoment Prepare = new ToolIntroMoment(BenchStage.Prepare, 0);

        private static ToolIntroSetup Setup(int level = 0, bool tutorial = false) => new ToolIntroSetup
        {
            Queue = true, Tutorial = tutorial, Level = level, ReferenceOn = true,
        };

        private static ToolIntro Intro(GameState s, ToolIntroSetup setup) => new ToolIntro(s, setup);

        [Test]
        public void Queue_MatchesTheHtmlOrderAndGroups()
        {
            var q = ToolIntro.Queue.Select(g => string.Join("+", g)).ToArray();
            CollectionAssert.AreEqual(new[]
            {
                "referencia", "borda", "pano", "panoMacio", "espalhar+juntar", "chumbo", "bandejas", "sugerir",
                "montesCor", "lupa", "localizador",
            }, q);
        }

        [Test]
        public void TagId_JoinsTheGroupAndRenamesThePiles()
        {
            Assert.AreEqual("espalhar", ToolIntro.TagId("juntar"));
            Assert.AreEqual("montes", ToolIntro.TagId("bandejas"));
            Assert.AreEqual("bandejas", ToolIntro.TagId("sugerir"));
            Assert.AreEqual("lupa", ToolIntro.TagId("lupa"));
        }

        [Test]
        public void IdOf_TheToolbarButtons()
        {
            Assert.AreEqual("borda", ToolIntro.IdOf(BenchTool.Border));
            Assert.AreEqual("referencia", ToolIntro.IdOf(BenchTool.Reference));
            Assert.AreEqual("espalhar", ToolIntro.IdOf(BenchTool.Spread));
            Assert.AreEqual("juntar", ToolIntro.IdOf(BenchTool.Gather));
            Assert.AreEqual("chumbo", ToolIntro.IdOf(BenchTool.Lead));
            Assert.AreEqual("bandejas", ToolIntro.IdOf(BenchTool.Piles));
            Assert.AreEqual("localizador", ToolIntro.IdOf(BenchTool.Locator));
            Assert.AreEqual("lupa", ToolIntro.IdOf(BenchTool.Magnifier));
            Assert.AreEqual("pano", ToolIntro.IdOf(BenchTool.Cloth));
        }

        [Test]
        public void ButtonOf_TheSuggestionsAndSoftClothUseTheirButtons()
        {
            // HTML: ftxA_btn.
            Assert.AreEqual(BenchTool.Piles, ToolIntro.ButtonOf("sugerir"));
            Assert.AreEqual(BenchTool.Piles, ToolIntro.ButtonOf("montesCor"));
            Assert.AreEqual(BenchTool.Cloth, ToolIntro.ButtonOf("panoMacio"));
            Assert.AreEqual(BenchTool.Gather, ToolIntro.ButtonOf("juntar"));
        }

        [Test]
        public void NewButtons_TheCurrentGroupUntilUsed()
        {
            // HTML: R1, nova no botão do grupo do bilhete ainda não usado.
            var s = new GameState();
            foreach (var id in new[] { "referencia", "borda" }) s.ToolIntros[id] = new ToolIntroRecord { Used = true };
            var intro = Intro(s, Setup(level: 1));
            intro.Next(Assemble, 0);
            intro.ConfirmCard(0);
            CollectionAssert.AreEquivalent(new[] { BenchTool.Spread, BenchTool.Gather }, intro.NewButtons());
            intro.Use("espalhar");
            CollectionAssert.IsEmpty(intro.NewButtons());
        }

        [Test]
        public void QueueOn_OffInTheSoloAssemblyPreset()
        {
            Assert.IsTrue(ToolIntroSetup.QueueOn(false));
            Assert.IsFalse(ToolIntroSetup.QueueOn(true));
        }

        [Test]
        public void TutorialOn_FirstOrderWithQueue_OrSoloAssemblyUntilDone()
        {
            Assert.IsTrue(ToolIntroSetup.TutorialOn(false, 0, true, false, false, false));
            Assert.IsFalse(ToolIntroSetup.TutorialOn(false, 1, true, false, false, false));
            Assert.IsFalse(ToolIntroSetup.TutorialOn(true, 0, true, false, false, false));
            Assert.IsTrue(ToolIntroSetup.TutorialOn(true, 99, false, true, false, false));
            Assert.IsFalse(ToolIntroSetup.TutorialOn(false, 0, false, true, true, false));
            Assert.IsFalse(ToolIntroSetup.TutorialOn(false, 0, false, true, false, true));
        }

        [Test]
        public void Next_ReferenceFirst_SkipsTheCardAndShowsTheTag()
        {
            var s = new GameState();
            var intro = Intro(s, Setup());
            intro.Next(Assemble, 0);
            Assert.IsNull(intro.PendingCard);
            CollectionAssert.AreEqual(new[] { "referencia" }, intro.Current);
            Assert.IsTrue(intro.Fresh);
            Assert.IsTrue(s.ToolIntros.ContainsKey("referencia"));
        }

        [Test]
        public void Next_WhileTheTagIsUnusedForUnderAMinute_Waits()
        {
            var intro = Intro(new GameState(), Setup());
            intro.Next(Assemble, 0);
            intro.Next(Assemble, 59.9);
            CollectionAssert.AreEqual(new[] { "referencia" }, intro.Current);
        }

        [Test]
        public void Next_AfterAMinuteUnused_MarksSkippedAndAsksTheBorderCard()
        {
            var s = new GameState();
            var intro = Intro(s, Setup());
            intro.Next(Assemble, 0);
            intro.Next(Assemble, 60);
            Assert.IsTrue(s.ToolIntros["referencia"].Skipped);
            Assert.IsNull(intro.Current);
            Assert.AreEqual("borda", intro.PendingCard);
            Assert.IsFalse(s.ToolIntros.ContainsKey("borda"));
        }

        [Test]
        public void ConfirmCard_PresentsTheGroupAndShowsTheTag()
        {
            var s = new GameState();
            s.ToolIntros["referencia"] = new ToolIntroRecord { Used = true };
            var intro = Intro(s, Setup());
            intro.Next(Assemble, 0);
            Assert.AreEqual("borda", intro.PendingCard);
            intro.Next(Assemble, 1);
            Assert.AreEqual("borda", intro.PendingCard, "o cartão aberto segura a fila");
            intro.ConfirmCard(5);
            Assert.IsNull(intro.PendingCard);
            CollectionAssert.AreEqual(new[] { "borda" }, intro.Current);
            Assert.AreEqual(5, intro.Since);
            Assert.IsTrue(s.ToolIntros.ContainsKey("borda"));
        }

        [Test]
        public void Tick_AfterAMinute_MovesOn()
        {
            var s = new GameState();
            var intro = Intro(s, Setup());
            intro.Next(Assemble, 0);
            intro.Tick(Assemble, 60);
            Assert.IsNull(intro.PendingCard);
            CollectionAssert.AreEqual(new[] { "referencia" }, intro.Current);
            intro.Tick(Assemble, 60.01);
            Assert.AreEqual("borda", intro.PendingCard);
        }

        [Test]
        public void Use_TheCurrentTool_MarksUsedAndClosesTheTag()
        {
            var s = new GameState();
            var intro = Intro(s, Setup());
            intro.Next(Assemble, 0);
            Assert.IsTrue(intro.Use("referencia"));
            Assert.IsTrue(s.ToolIntros["referencia"].Used);
            Assert.IsNull(intro.Current);
            Assert.IsFalse(intro.Use("referencia"), "já usada");
            Assert.IsFalse(intro.Use("lupa"), "ainda não apresentada");
        }

        [Test]
        public void Use_OneOfAGroup_MarksTheWholeGroup()
        {
            var s = new GameState();
            foreach (var id in new[] { "referencia", "borda", "pano", "panoMacio" })
                s.ToolIntros[id] = new ToolIntroRecord { Used = true };
            var intro = Intro(s, Setup(level: 1));
            intro.Next(Assemble, 0);
            Assert.AreEqual("espalhar", intro.PendingCard);
            intro.ConfirmCard(0);
            CollectionAssert.AreEqual(new[] { "espalhar", "juntar" }, intro.Current);
            Assert.IsTrue(intro.Use("juntar"));
            Assert.IsTrue(s.ToolIntros["espalhar"].Used);
            Assert.IsTrue(s.ToolIntros["juntar"].Used);
        }

        [Test]
        public void Next_GroupNotReadyYet_StopsTheQueue()
        {
            var s = new GameState();
            s.ToolIntros["referencia"] = new ToolIntroRecord { Used = true };
            var setup = Setup();
            setup.Cleaning = true;
            var intro = Intro(s, setup);
            intro.Next(Prepare, 0);
            Assert.IsNull(intro.PendingCard, "a borda é do montar e trava a fila na preparação");
            intro.Next(Assemble, 0);
            Assert.AreEqual("borda", intro.PendingCard);
        }

        [Test]
        public void Next_UnavailableGroup_IsSkippedWithoutMarking()
        {
            var s = new GameState();
            foreach (var id in new[] { "referencia", "borda" }) s.ToolIntros[id] = new ToolIntroRecord { Used = true };
            var intro = Intro(s, Setup(level: 2));
            intro.Next(Assemble, 0);
            Assert.AreEqual("espalhar", intro.PendingCard, "sem limpeza, o pano e o pano macio passam");
            Assert.IsFalse(s.ToolIntros.ContainsKey("pano"));
        }

        [Test]
        public void Next_ClothIsOnlyReadyWhilePreparing()
        {
            var s = new GameState();
            foreach (var id in new[] { "referencia", "borda" }) s.ToolIntros[id] = new ToolIntroRecord { Used = true };
            var setup = Setup();
            setup.Cleaning = true;
            var intro = Intro(s, setup);
            intro.Next(Assemble, 0);
            Assert.IsNull(intro.PendingCard);
            intro.Next(Prepare, 0);
            Assert.AreEqual("pano", intro.PendingCard);
        }

        [Test]
        public void Next_Tutorial_BorderWaitsForThreePieces()
        {
            var s = new GameState();
            s.ToolIntros["referencia"] = new ToolIntroRecord { Used = true };
            var intro = Intro(s, Setup(tutorial: true));
            intro.Next(new ToolIntroMoment(BenchStage.Assemble, 2), 0);
            Assert.IsNull(intro.PendingCard);
            intro.Next(new ToolIntroMoment(BenchStage.Assemble, 3), 0);
            Assert.AreEqual("borda", intro.PendingCard);
        }

        [Test]
        public void Next_NothingWhileSolderingFinishedOrBlocked()
        {
            var intro = Intro(new GameState(), Setup());
            intro.Next(new ToolIntroMoment(BenchStage.Solder, 0), 0);
            intro.Next(new ToolIntroMoment(BenchStage.Assemble, 0, finished: true), 0);
            intro.Next(new ToolIntroMoment(BenchStage.Assemble, 0, blocked: true), 0);
            Assert.IsNull(intro.Current);
            Assert.IsNull(intro.PendingCard);
        }

        [Test]
        public void Next_QueueOff_OnlyReferenceAndBorderInTheTutorial()
        {
            var s = new GameState();
            foreach (var id in new[] { "referencia", "borda" }) s.ToolIntros[id] = new ToolIntroRecord { Used = true };
            var setup = new ToolIntroSetup { Tutorial = true, Level = 2, ReferenceOn = true, SoloAssembly = true };
            var intro = Intro(s, setup);
            intro.Next(Assemble, 0);
            Assert.IsNull(intro.PendingCard);
            Assert.IsNull(intro.Current);
        }

        [Test]
        public void Next_Off_DoesNothing()
        {
            var intro = Intro(new GameState(), new ToolIntroSetup { ReferenceOn = true });
            intro.Next(Assemble, 0);
            Assert.IsFalse(intro.On);
            Assert.IsNull(intro.Current);
        }

        [Test]
        public void Next_SuggestWithoutTheColorPiles_AsksTheShapeCard()
        {
            var s = new GameState();
            foreach (var id in new[] { "referencia", "borda", "espalhar", "juntar", "chumbo", "bandejas" })
                s.ToolIntros[id] = new ToolIntroRecord { Used = true };
            var setup = Setup(level: 2);
            setup.PilesByShape = true;
            var intro = Intro(s, setup);
            intro.Next(Assemble, 0);
            Assert.AreEqual("sugerirForma", intro.PendingCard);
            intro.ConfirmCard(0);
            CollectionAssert.AreEqual(new[] { "sugerir" }, intro.Current);
        }

        [Test]
        public void Available_ColorPilesNeverInTheHouse()
        {
            var s = new GameState();
            s.ToolIntros["bandejas"] = new ToolIntroRecord { Used = true };
            var setup = Setup(level: 2);
            setup.PilesByColor = true;
            Assert.IsFalse(Intro(s, setup).Available("montesCor"));
            Assert.IsTrue(Intro(s, setup).Available("sugerir"));
        }

        [Test]
        public void Available_ByLevelAndShop()
        {
            var setup = Setup(level: 1);
            var intro = Intro(new GameState(), setup);
            Assert.IsTrue(intro.Available("espalhar"));
            Assert.IsFalse(intro.Available("chumbo"));
            Assert.IsFalse(intro.Available("lupa"));
            setup.MagnifierAvailable = true;
            Assert.IsTrue(Intro(new GameState(), setup).Available("lupa"));
            Assert.IsTrue(Intro(new GameState(), new ToolIntroSetup { SoloAssembly = true }).Available("chumbo"));
        }

        [Test]
        public void Available_SoftClothNeedsTheClothPresented()
        {
            var s = new GameState();
            var setup = Setup();
            setup.Cleaning = true;
            setup.SoftCloth = true;
            Assert.IsFalse(Intro(s, setup).Available("panoMacio"));
            s.ToolIntros["pano"] = new ToolIntroRecord();
            Assert.IsTrue(Intro(s, setup).Available("panoMacio"));
        }

        [Test]
        public void Use_ClothWithTheSoftClothTag_CountsAsTheSoftCloth()
        {
            var s = new GameState();
            foreach (var id in new[] { "referencia", "borda" }) s.ToolIntros[id] = new ToolIntroRecord { Used = true };
            s.ToolIntros["pano"] = new ToolIntroRecord { Used = true };
            var setup = Setup();
            setup.Cleaning = true;
            setup.SoftCloth = true;
            var intro = Intro(s, setup);
            intro.Next(Prepare, 0);
            Assert.AreEqual("panoMacio", intro.PendingCard);
            intro.ConfirmCard(0);
            Assert.IsTrue(intro.Use("pano"));
            Assert.IsTrue(s.ToolIntros["panoMacio"].Used);
        }

        [Test]
        public void Visible_HidesUnpresentedToolsWhileTheQueueRuns()
        {
            var s = new GameState();
            var intro = Intro(s, Setup());
            Assert.IsFalse(intro.Visible("borda"));
            Assert.IsTrue(intro.Visible("pano"));
            s.ToolIntros["borda"] = new ToolIntroRecord();
            Assert.IsTrue(intro.Visible("borda"));
            var tut = Intro(new GameState(), new ToolIntroSetup { Tutorial = true, SoloAssembly = true });
            Assert.IsTrue(tut.Visible("espalhar"));
            Assert.IsFalse(tut.Visible("referencia"));
            Assert.IsTrue(Intro(new GameState(), new ToolIntroSetup()).Visible("borda"));
        }

        [Test]
        public void Resume_PresentedButUntouched_ShowsTheTagAgainWithoutTheCard()
        {
            var s = new GameState();
            s.ToolIntros["referencia"] = new ToolIntroRecord { Used = true };
            s.ToolIntros["borda"] = new ToolIntroRecord();
            var intro = Intro(s, Setup());
            intro.Resume(Assemble, 3);
            CollectionAssert.AreEqual(new[] { "borda" }, intro.Current);
            Assert.IsFalse(intro.Fresh);
            Assert.AreEqual(3, intro.Since);
        }

        [Test]
        public void Resume_NothingToResume_FallsBackToNext()
        {
            var intro = Intro(new GameState(), Setup());
            intro.Resume(Assemble, 0);
            CollectionAssert.AreEqual(new[] { "referencia" }, intro.Current);
        }

        [Test]
        public void PieceFitted_InTheTutorial_UsesTheReference()
        {
            var s = new GameState();
            var intro = Intro(s, Setup(tutorial: true));
            intro.Next(Assemble, 0);
            Assert.IsTrue(intro.PieceFitted());
            Assert.IsTrue(s.ToolIntros["referencia"].Used);
            Assert.IsFalse(Intro(new GameState(), Setup()).PieceFitted());
        }

        [Test]
        public void Objective_ShownInTheTutorialBeforeTheFirstPiece()
        {
            var s = new GameState();
            Assert.IsTrue(Intro(s, Setup(tutorial: true)).ShowObjective(0));
            Assert.IsFalse(Intro(s, Setup(tutorial: true)).ShowObjective(1));
            Assert.IsFalse(Intro(s, Setup()).ShowObjective(0));
            s.ObjectiveSeen = true;
            Assert.IsFalse(Intro(s, Setup(tutorial: true)).ShowObjective(0));
        }

        [Test]
        public void ObjectiveDone_MarksSeen_AndEndsTheSoloTutorial()
        {
            var s = new GameState();
            Intro(s, Setup(tutorial: true)).ObjectiveDone();
            Assert.IsTrue(s.ObjectiveSeen);
            Assert.IsFalse(s.ToolTutorialDone);
            var solo = new GameState();
            Intro(solo, new ToolIntroSetup { Tutorial = true, SoloAssembly = true }).ObjectiveDone();
            Assert.IsTrue(solo.ToolTutorialDone);
        }
    }
}
