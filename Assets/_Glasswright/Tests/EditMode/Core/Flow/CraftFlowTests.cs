using Glasswright.Core.Flow;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>
    /// B16 · "A casa faz": só a opção da aba Ofício pula uma etapa; caixote e pano são sempre da casa. Na 2ª vez que a
    /// visita, a medição, a instalação ou o cavalete são completados, a Ada deixa um bilhete (uma vez no jogo).
    /// HTML: NV.oficio/NV.auto (L1989–2004) e NV.rep (L2026).
    /// </summary>
    public sealed class CraftFlowTests
    {
        [Test]
        public void IsAuto_ByDefault_EveryStageIsPlayed()
        {
            var s = new GameState();
            foreach (var st in new[] { CraftStage.Visit, CraftStage.Measure, CraftStage.Install, CraftStage.Easel, CraftStage.Putty, CraftStage.Cut, CraftStage.Unload })
                Assert.IsFalse(CraftFlow.IsAuto(s, st), st.ToString());
        }

        [Test]
        public void IsAuto_CrateAndCloth_AreAlwaysTheHouses()
        {
            var s = new GameState();
            Assert.IsTrue(CraftFlow.IsAuto(s, CraftStage.Crate));
            Assert.IsTrue(CraftFlow.IsAuto(s, CraftStage.Cloth));
        }

        [Test]
        public void IsAuto_StageChosenInTheCraftTab_IsTheHouses()
        {
            // HTML: NV.auto lê a opção oficio.* da bancada: "automatica" ou "pular" é a casa que faz.
            var s = new GameState();
            s.Options["oficio.medicao"] = "automatica";
            s.Options["oficio.instalacao"] = "pular";
            s.Options["oficio.visita"] = "completa";

            Assert.IsTrue(CraftFlow.IsAuto(s, CraftStage.Measure));
            Assert.IsTrue(CraftFlow.IsAuto(s, CraftStage.Install));
            Assert.IsFalse(CraftFlow.IsAuto(s, CraftStage.Visit));
            Assert.IsFalse(CraftFlow.IsAuto(s, CraftStage.Cut), "sem a opção no save, a etapa é jogada");
        }

        [Test]
        public void IsAuto_PuristStyle_HouseVisitsMeasuresCleansAndInstalls()
        {
            var c = HtmlContent.Instance;
            var s = NewGameFactory.Create(c);
            OptionsFlow.ApplyPreset(s, c, PlayStyle.Purist);

            Assert.IsTrue(CraftFlow.IsAuto(s, CraftStage.Visit));
            Assert.IsTrue(CraftFlow.IsAuto(s, CraftStage.Measure));
            Assert.IsTrue(CraftFlow.IsAuto(s, CraftStage.Install));
            Assert.IsTrue(CraftFlow.IsAuto(s, CraftStage.Cleaning));
            Assert.IsFalse(CraftFlow.IsAuto(s, CraftStage.Cut));
        }

        [Test]
        public void Repeat_SecondMeasure_AsksForAdasNoteOnce()
        {
            var s = new GameState();

            Assert.IsFalse(CraftFlow.Repeat(s, CraftStage.Measure));
            Assert.IsTrue(CraftFlow.Repeat(s, CraftStage.Measure));
            Assert.IsTrue(s.CraftNoteShown);
            Assert.IsFalse(CraftFlow.Repeat(s, CraftStage.Measure));
            Assert.AreEqual(3, s.StageRepeats[nameof(CraftStage.Measure)]);
        }

        [Test]
        public void Repeat_AfterTheNote_AnotherStageNeverAsksAgain()
        {
            var s = new GameState();
            CraftFlow.Repeat(s, CraftStage.Visit);
            CraftFlow.Repeat(s, CraftStage.Visit);

            CraftFlow.Repeat(s, CraftStage.Install);
            Assert.IsFalse(CraftFlow.Repeat(s, CraftStage.Install));
        }

        [TestCase(CraftStage.Crate)]
        [TestCase(CraftStage.Unload)]
        [TestCase(CraftStage.Putty)]
        public void Repeat_StagesWithoutANote_OnlyCount(CraftStage stage)
        {
            var s = new GameState();
            CraftFlow.Repeat(s, stage);

            Assert.IsFalse(CraftFlow.Repeat(s, stage));
            Assert.IsFalse(s.CraftNoteShown);
            Assert.AreEqual(2, s.StageRepeats[stage.ToString()]);
        }

        [Test]
        public void NoteDeferred_SceneWasBusy_TheNextRepeatAsksAgain()
        {
            // HTML: se a cena não estava livre 4 s depois, reps volta a 1 e a flag é desfeita.
            var s = new GameState();
            CraftFlow.Repeat(s, CraftStage.Easel);
            CraftFlow.Repeat(s, CraftStage.Easel);

            CraftFlow.NoteDeferred(s, CraftStage.Easel);

            Assert.IsFalse(s.CraftNoteShown);
            Assert.AreEqual(1, s.StageRepeats[nameof(CraftStage.Easel)]);
            Assert.IsTrue(CraftFlow.Repeat(s, CraftStage.Easel));
        }
    }
}
