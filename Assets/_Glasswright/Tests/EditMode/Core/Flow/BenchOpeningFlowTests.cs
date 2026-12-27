using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Bench.Tools;
using Glasswright.Core.Flow;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>
    /// D01 · a mesa abre a partir da encomenda, contra o golden bench-order-opening.json: o aceitar sorteia a semente
    /// (e5) e deriva a sementeMesa; a abertura (gr) entrega ao new C7 o vitral, o corte, o tamanho, a escala, as duas
    /// sementes, o restauro parcial e as sujas do M2, zeradas quando a casa faz a limpeza (oficio.limpeza "pular");
    /// reiniciar a mesa sorteia só a sementeMesa.
    /// </summary>
    public sealed class BenchOpeningFlowTests
    {
        private static readonly HtmlContent C = HtmlContent.Instance;

        public static IEnumerable<TestCaseData> Cases() =>
            ((JArray)Golden.File("bench-order-opening")["cases"]!).Select(c => new TestCaseData((string)c["name"])
                .SetName("Open_" + (string)c["name"] + "_MatchesHtml"));

        private static JObject Case(string name) =>
            (JObject)((JArray)Golden.File("bench-order-opening")["cases"]!).First(c => (string)c["name"] == name);

        /// <summary>O Math.random do caso, em ordem; falha se a regra sortear a mais.</summary>
        private static Func<double> Random(JObject c)
        {
            var queue = new Queue<double>(((JArray)c["random"]!).Select(t => (double)t));
            return () =>
            {
                Assert.IsTrue(queue.Count > 0, "sorteio a mais");
                return queue.Dequeue();
            };
        }

        private static GameState State(JObject c)
        {
            var s = NewGameFactory.Create(C);
            if ((bool)c["skipCleaning"]!) OptionsFlow.SetOption(s, C, "oficio.limpeza", "pular");
            return s;
        }

        [TestCaseSource(nameof(Cases))]
        public void Open(string name)
        {
            var c = Case(name);
            var order = (string)c["order"]!;
            var s = State(c);
            var random = Random(c);

            OrderFlow.Accept(s, C, order, random);
            var record = s.BenchOrders[order];
            var accepted = (JObject)c["accepted"]!;
            Assert.AreEqual((uint)accepted["seed"]!, record.Seed, "semente ao aceitar");
            Assert.AreEqual((uint)accepted["tableSeed"]!, record.TableSeed, "sementeMesa ao aceitar");
            Assert.AreEqual((int?)accepted["size"], record.Size, "tamanho ao aceitar");
            Assert.AreEqual((string)accepted["scale"] == "curta", record.ShortScale, "escala ao aceitar");

            var opening = BenchOpeningFlow.Open(s, C, order, random);
            var expected = (JObject)c["opening"]!;
            Assert.AreEqual((string)expected["window"], opening.StainedGlass, "vitral");
            Assert.AreEqual((string)expected["cut"], opening.Cut, "corte");
            Assert.AreEqual((int?)expected["size"], opening.Size, "tamanho");
            Assert.AreEqual((string)expected["scale"] == "curta", opening.ShortScale, "escala");
            var setup = opening.Setup;
            Assert.AreEqual((uint)expected["seed"]!, setup.PieceSeed, "semente");
            Assert.AreEqual((uint)expected["tableSeed"]!, setup.Seed, "sementeMesa");
            Assert.AreEqual((int)expected["partial"]!, setup.PartialPercent, "parcial");
            Assert.AreEqual((int)expected["dirty"]!, setup.DirtyCount, "sujas");

            BenchOpeningFlow.Restart(s, order, random);
            Assert.AreEqual((uint)c["restartTableSeed"]!, record.TableSeed, "sementeMesa ao reiniciar");
            Assert.AreEqual((uint)accepted["seed"]!, record.Seed, "a semente fica ao reiniciar");
        }

        [Test]
        public void Accept_AgainWithSeeds_KeepsThem()
        {
            var s = NewGameFactory.Create(C);
            OrderFlow.Accept(s, C, "E01", () => .25);
            var record = s.BenchOrders["E01"];
            var seed = record.Seed;
            var tableSeed = record.TableSeed;

            OrderFlow.Accept(s, C, "E01", () => throw new AssertionException("não sorteia de novo"));

            Assert.AreEqual(seed, record.Seed);
            Assert.AreEqual(tableSeed, record.TableSeed);
        }

        [Test]
        public void Open_WithoutTableSeed_DerivesItFromTheSeed()
        {
            // HTML: gr, c = A.sementeMesa ?? (A.semente ^ 1540483477) >>> 0.
            var s = NewGameFactory.Create(C);
            OrderFlow.Accept(s, C, "E02", () => .5);
            var record = s.BenchOrders["E02"];
            record.TableSeed = null;

            var setup = BenchOpeningFlow.Open(s, C, "E02", () => throw new AssertionException("não sorteia")).Setup;

            Assert.AreEqual(TableSetup.TableSeedFor(record.Seed!.Value), setup.Seed);
        }

        [TestCase("E02", DirtKind.Dust)]
        [TestCase("E05", DirtKind.Wax)]
        [TestCase("E07", DirtKind.Moss)]
        [TestCase("E09", DirtKind.Salt)]
        [TestCase("E12", DirtKind.Soot)]
        public void Open_DirtKind_FollowsTheOrderRoom(string order, DirtKind expected)
        {
            // HTML: gr, sujeiraTipo = { biblioteca: fuligem, estufa: musgo, lanterna: sal, capela: cera, nave: cera,
            // estacao: fuligem }[M2[enc].comodo] || poeira (D03).
            var s = NewGameFactory.Create(C);
            OrderFlow.Accept(s, C, order, () => .5);

            Assert.AreEqual(expected, BenchOpeningFlow.Open(s, C, order).Setup.DirtKind);
        }

        [Test]
        public void Open_AfterRestartWithKeptDirt_PassesItToTheTable()
        {
            // HTML: za, L.ir("T06", { enc, sujeiraMantida: v.sujeiraAtual() }) até o gr (D03).
            var s = NewGameFactory.Create(C);
            OrderFlow.Accept(s, C, "E02", () => .5);
            var kept = new Dictionary<int, string> { [3] = null, [7] = "AAAA" };

            BenchOpeningFlow.Restart(s, "E02", () => .25);
            var setup = BenchOpeningFlow.Open(s, C, "E02", keptDirt: kept).Setup;

            Assert.AreSame(kept, setup.KeptDirt);
            Assert.IsNull(BenchOpeningFlow.Open(s, C, "E02").Setup.KeptDirt, "abrir sem recomeçar não mantém nada");
        }

        [TestCase("E01", 0, 0, true)]
        [TestCase("E01", 3, 3, true)]
        [TestCase("E05", 1, 3, false)]
        public void Open_ToolLevelAndTutorial_FollowTheOrderAndTheBench(string order, int built, int level, bool tutorial)
        {
            // HTML: gwNivF(e4) = max(V1.indexOf(enc), de.ferrNiv); ftxTut só na primeira encomenda.
            var s = NewGameFactory.Create(C);
            s.ToolLevel = built;
            OrderFlow.Accept(s, C, order, () => .5);

            var tools = BenchOpeningFlow.Open(s, C, order).Tools;

            Assert.AreEqual(level, tools.Level);
            Assert.IsTrue(tools.Intro, "HTML: ftxQ");
            Assert.AreEqual(tutorial, tools.Tutorial);
            Assert.AreEqual(tutorial, tools.FirstOrder);
            Assert.IsFalse(tools.CountsRecords);
            Assert.IsFalse(tools.Challenge);
        }

        [Test]
        public void Open_TableOptions_FollowTheGame()
        {
            var s = NewGameFactory.Create(C);
            OrderFlow.Accept(s, C, "E01", () => .5);

            var o = BenchOpeningFlow.Open(s, C, "E01").Options;
            Assert.IsFalse(o.AutomaticSolder);
            Assert.IsTrue(o.ShortSolder, "HTML: flags.primeiraSolda");
            Assert.IsTrue(o.SolderTutorial, "HTML: !flags.gwSoldaTut");
            Assert.AreEqual(PolishMode.Gesture, o.Polish);
            Assert.IsFalse(o.HouseCuts);
            Assert.IsFalse(o.ClickGestures);
            Assert.AreEqual(GestureTime.Normal, o.GestureTime);
            Assert.IsTrue(o.Figures);
            Assert.IsTrue(o.Counter);
            Assert.IsTrue(o.LightTable);
            Assert.IsTrue(o.RightSpotGlow && o.FirstTableGlow);
            Assert.AreEqual(CameraCorner.None, o.CameraCorner);

            s.FirstSolderDone = s.SolderTutorialDone = true;
            foreach (var (id, value) in new[]
                     {
                         ("oficio.solda", "automatica"), ("oficio.polimento", "rapido"), ("oficio.corte", "automatica"),
                         ("acesso.gestos_clique", "ligado"), ("acesso.tempo_gestos", "sem_pressa"),
                         ("acesso.alternar", "ligado"), ("acesso.simbolos", "ligados"),
                         ("controles.inverter_roda", "ligado"), ("mesa.figuras", "desligadas"),
                         ("mesa.radial_foco", "ligado"), ("mesa.contador", "desligado"), ("mesa.luz", "desligada"),
                         ("mesa.silhueta", "escondido"), ("mesa.brilho", "desligado"),
                         ("streamer.canto", "inf_esq"),
                     })
                OptionsFlow.SetOption(s, C, id, value);

            o = BenchOpeningFlow.Open(s, C, "E01").Options;
            Assert.IsTrue(o.AutomaticSolder);
            Assert.IsFalse(o.ShortSolder);
            Assert.IsFalse(o.SolderTutorial);
            Assert.AreEqual(PolishMode.Quick, o.Polish);
            Assert.IsTrue(o.HouseCuts);
            Assert.IsTrue(o.ClickGestures);
            Assert.AreEqual(GestureTime.NoRush, o.GestureTime);
            Assert.IsTrue(o.ToggleHold);
            Assert.IsFalse(o.RightSpotGlow);
            Assert.AreEqual(CameraCorner.BottomLeft, o.CameraCorner);
            Assert.IsTrue(o.ColorSymbols);
            Assert.IsTrue(o.InvertWheel);
            Assert.IsFalse(o.Figures);
            Assert.IsTrue(o.RadialFocus);
            Assert.IsFalse(o.Counter);
            Assert.IsFalse(o.LightTable);
            Assert.IsFalse(o.Silhouette);
        }

        [Test]
        public void Keep_TableGoesToTheNextOpening_UntilRestartOrTheEnd()
        {
            var s = NewGameFactory.Create(C);
            OrderFlow.Accept(s, C, "E01", () => .5);
            Assert.IsNull(BenchOpeningFlow.Open(s, C, "E01").Setup.Saved);

            var table = new BenchTableSave();
            Assert.IsTrue(BenchOpeningFlow.Keep(s, "E01", table));
            Assert.AreSame(table, BenchOpeningFlow.Open(s, C, "E01").Setup.Saved);

            BenchOpeningFlow.Restart(s, "E01", () => .3);
            Assert.IsNull(BenchOpeningFlow.Open(s, C, "E01").Setup.Saved, "HTML: za, F.mesa = null");

            BenchOpeningFlow.Keep(s, "E01", table);
            Assert.IsTrue(ProductionFlow.CompleteOnBench(s));
            Assert.IsNull(s.BenchOrders["E01"].Table, "HTML: cs, enc(o).mesa = null");
            Assert.IsFalse(BenchOpeningFlow.Keep(s, "E01", table), "o vitral já está montado");
        }

        private static GameState WithBoard(string cut = "classico", int size = 108, string scale = "real")
        {
            var s = NewGameFactory.Create(C);
            s.ActiveBoard = new GalleryBoard { StainedGlass = "V02", Cut = cut, Size = size, Scale = scale, Pieces = size };
            return s;
        }

        [Test]
        public void OpenGallery_IsAFreeTable()
        {
            // HTML: gr({ livre: !0 }), n = e5(), c = (n ^ 2654435769) >>> 0, sem parcial nem sujas, e4 = 99.
            var s = WithBoard(scale: "curta");
            s.ToolLevel = 2;

            var o = BenchOpeningFlow.OpenGallery(s, C, () => .5);

            Assert.AreEqual("V02", o.StainedGlass);
            Assert.AreEqual("classico", o.Cut);
            Assert.AreEqual(108, o.Size);
            Assert.IsTrue(o.ShortScale);
            var seed = BenchOpeningFlow.Seed(() => .5);
            Assert.AreEqual(seed, o.Setup.PieceSeed);
            Assert.AreEqual(seed ^ 2654435769u, o.Setup.Seed);
            Assert.AreEqual(0, o.Setup.PartialPercent);
            Assert.AreEqual(0, o.Setup.DirtyCount);
            Assert.IsNull(o.Setup.Saved);
            Assert.IsTrue(o.Tools.Free);
            Assert.AreEqual(2, o.Tools.Level, "HTML: gwNivF(99) = de.ferrNiv");
            Assert.IsFalse(o.Tools.Tutorial, "HTML: ftxTut, !a");
            Assert.IsFalse(o.Tools.FirstOrder);
            Assert.IsTrue(s.GalleryTables[s.ActiveBoard.Key].CutDone, "HTML: m.o.livre não abre a mesa de corte");
        }

        [Test]
        public void KeepGallery_TableComesBack_UntilRestart()
        {
            var s = WithBoard();
            var seed = BenchOpeningFlow.OpenGallery(s, C, () => .5).Setup.Seed;
            var table = new BenchTableSave();
            var key = s.ActiveBoard.Key;

            Assert.IsTrue(BenchOpeningFlow.KeepGallery(s, key, table));
            var again = BenchOpeningFlow.OpenGallery(s, C, () => .9);
            Assert.AreSame(table, again.Setup.Saved);
            Assert.AreEqual(seed, again.Setup.Seed, "a mesa guardada volta com a semente dela");

            BenchOpeningFlow.RestartGallery(s, key);
            again = BenchOpeningFlow.OpenGallery(s, C, () => .9);
            Assert.IsNull(again.Setup.Saved, "HTML: za, ftq_tirarMesaLivre(h)");
            Assert.AreNotEqual(seed, again.Setup.Seed);
        }

        [Test]
        public void KeepGallery_FinishedOrOtherBoard_IsRefused()
        {
            var s = WithBoard();
            var key = s.ActiveBoard.Key;
            BenchOpeningFlow.OpenGallery(s, C, () => .5);
            Assert.IsFalse(BenchOpeningFlow.KeepGallery(s, "V01|classico|48|real", new BenchTableSave()));
            Assert.IsFalse(BenchOpeningFlow.KeepGallery(s, key, null));
            BenchOpeningFlow.KeepGallery(s, key, new BenchTableSave());

            GalleryFlow.CompleteOnBench(s);

            CollectionAssert.IsEmpty(s.GalleryTables, "HTML: cs, ftq_tirarMesaLivre(h)");
            Assert.IsFalse(BenchOpeningFlow.KeepGallery(s, key, new BenchTableSave()));
        }

        [Test]
        public void Open_Purist_SkipsThePolish()
        {
            // HTML: ftq_temPolir = !f.soMontar() && …, mesmo com a opção "gesto".
            var s = NewGameFactory.Create(C);
            OptionsFlow.ApplyPreset(s, C, PlayStyle.Purist);
            OptionsFlow.SetOption(s, C, "oficio.polimento", "gesto");
            OrderFlow.Accept(s, C, "E02", () => .5);

            Assert.AreEqual(PolishMode.Skip, BenchOpeningFlow.Open(s, C, "E02").Options.Polish);
        }

        [Test]
        public void Open_PuristAndChallenge_CountRecordsAndGiveTheSeal()
        {
            // HTML: economia "recordes", soMontar sem a fila da Ada; mesaDesafio com todas as opções da mesa.
            var s = NewGameFactory.Create(C);
            OptionsFlow.ApplyPreset(s, C, PlayStyle.Purist, TableLevel.Challenge);
            OrderFlow.Accept(s, C, "E02", () => .5);

            var tools = BenchOpeningFlow.Open(s, C, "E02").Tools;

            Assert.IsTrue(tools.CountsRecords);
            Assert.IsTrue(tools.SoloAssembly);
            Assert.IsFalse(tools.Intro);
            Assert.IsTrue(tools.Challenge);
            Assert.AreEqual(OptionsFlow.Value(s, C, "mesa.mao_guia") == "ligada", tools.GuideHand);
        }

        [Test]
        public void Seed_FromRandom_TruncatesLikeE5()
        {
            // HTML: e5 = () => Math.random() * 4294967295 >>> 0.
            Assert.AreEqual(0u, BenchOpeningFlow.Seed(() => 0));
            Assert.AreEqual(2147483647u, BenchOpeningFlow.Seed(() => .5));
            Assert.AreEqual(4294967294u, BenchOpeningFlow.Seed(() => .9999999999999999));
        }
    
        [Test]
        public void Open_WorkshopNormal_TableWithoutTurnsFlipsOrClusters()
        {
            // HTML: new C7 lê mesa.rotacao, mesa.viradas, mesa.encaixe (Rc), mesa.blocos (ftq_blocosLigados) e
            // oficio.separacao; a Oficina na mesa Normal deixa tudo desligado e o encaixe normal.
            var s = NewGameFactory.Create(C);
            OrderFlow.Accept(s, C, "E01", () => .5);

            var setup = BenchOpeningFlow.Open(s, C, "E01").Setup;

            Assert.IsFalse(setup.Rotation, "giros");
            Assert.IsFalse(setup.Flips, "viradas");
            Assert.IsFalse(setup.Clusters, "blocos");
            Assert.AreEqual(SnapTolerance.Normal, setup.Snap, "encaixe");
            Assert.IsFalse(setup.ManualSeparation, "separação");
        }

        [Test]
        public void Open_ChallengeTable_TurnsExactSnapAndClusters()
        {
            var s = NewGameFactory.Create(C);
            OptionsFlow.ApplyTable(s, C, TableLevel.Challenge);
            OrderFlow.Accept(s, C, "E01", () => .5);

            var setup = BenchOpeningFlow.Open(s, C, "E01").Setup;

            Assert.IsTrue(setup.Rotation, "giros");
            Assert.IsFalse(setup.Flips, "viradas (desligadas em toda mesa)");
            Assert.IsTrue(setup.Clusters, "blocos");
            Assert.AreEqual(SnapTolerance.Exact, setup.Snap, "encaixe");
        }

        [TestCase("tolerante", SnapTolerance.Tolerant)]
        [TestCase("normal", SnapTolerance.Normal)]
        [TestCase("exato", SnapTolerance.Exact)]
        public void Open_SnapOption_SetsTheTolerance(string value, SnapTolerance expected)
        {
            var s = NewGameFactory.Create(C);
            OptionsFlow.SetOption(s, C, "mesa.encaixe", value);
            OrderFlow.Accept(s, C, "E01", () => .5);

            Assert.AreEqual(expected, BenchOpeningFlow.Open(s, C, "E01").Setup.Snap);
        }

        [Test]
        public void Open_ManualSeparationAndFlips_FromTheOptions()
        {
            var s = NewGameFactory.Create(C);
            OptionsFlow.SetOption(s, C, "oficio.separacao", "manual");
            OptionsFlow.SetOption(s, C, "mesa.viradas", "ligada");
            OrderFlow.Accept(s, C, "E01", () => .5);

            var setup = BenchOpeningFlow.Open(s, C, "E01").Setup;

            Assert.IsTrue(setup.ManualSeparation);
            Assert.IsTrue(setup.Flips);
        }

        [TestCase(TableLevel.Calm, ReferenceMode.Table)]
        [TestCase(TableLevel.Normal, ReferenceMode.Window)]
        [TestCase(TableLevel.Challenge, ReferenceMode.Off)]
        public void Open_TableLevel_SetsTheReference(TableLevel level, ReferenceMode expected)
        {
            // HTML: mesa.referencia (tranquila "mesa", normal "janela", desafio "desligada") → refModo.
            var s = NewGameFactory.Create(C);
            OptionsFlow.ApplyTable(s, C, level);
            OrderFlow.Accept(s, C, "E01", () => .5);

            Assert.AreEqual(expected, BenchOpeningFlow.Open(s, C, "E01").Setup.Reference);
        }

        [Test]
        public void Open_Workshop_ShopToolsOnlyWhenBought()
        {
            // HTML: mesa.localizador "comprado", mesa.lupa "comprada", mesa.bandejas "compradas" na Oficina.
            var s = NewGameFactory.Create(C);
            OrderFlow.Accept(s, C, "E01", () => .5);

            var tools = BenchOpeningFlow.Open(s, C, "E01").Tools;

            Assert.AreEqual(ToolAccess.Bought, tools.Locator);
            Assert.AreEqual(ToolAccess.Bought, tools.Magnifier);
            Assert.AreEqual(ToolAccess.Bought, tools.PileHelp);
            Assert.IsFalse(tools.Cozy);
        }

        [Test]
        public void Open_Cozy_ShopToolsAlwaysAndTidyTable()
        {
            // HTML: o Aconchego liga localizador, lupa e bandejas; "Arrumar a mesa" só com presetBase "aconchego".
            var s = NewGameFactory.Create(C);
            OptionsFlow.ApplyPreset(s, C, PlayStyle.Cozy);
            OrderFlow.Accept(s, C, "E01", () => .5);

            var tools = BenchOpeningFlow.Open(s, C, "E01").Tools;

            Assert.AreEqual(ToolAccess.Always, tools.Locator);
            Assert.AreEqual(ToolAccess.Always, tools.Magnifier);
            Assert.AreEqual(ToolAccess.Always, tools.PileHelp);
            Assert.IsTrue(tools.Cozy);
        }

        [Test]
        public void Open_Purist_NoLocatorNorMagnifierButPiles()
        {
            var s = NewGameFactory.Create(C);
            OptionsFlow.ApplyPreset(s, C, PlayStyle.Purist);
            OrderFlow.Accept(s, C, "E01", () => .5);

            var tools = BenchOpeningFlow.Open(s, C, "E01").Tools;

            Assert.AreEqual(ToolAccess.Never, tools.Locator);
            Assert.AreEqual(ToolAccess.Never, tools.Magnifier);
            Assert.AreEqual(ToolAccess.Always, tools.PileHelp);
            Assert.IsFalse(tools.Cozy);
        }
}
}
