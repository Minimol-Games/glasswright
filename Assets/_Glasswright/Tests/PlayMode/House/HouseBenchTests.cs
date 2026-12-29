using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.Achievements;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Content;
using Glasswright.Core.House;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.UI.Bench;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// C13, D01 · a mesa da oficina abre a bancada da encomenda corrente por cima da casa, e o "Levantar da mesa" da
    /// pausa volta à oficina (HTML: GW.station, GW.openBench, GW.benchPause, GW.closeBench(!1)).
    /// </summary>
    public sealed class HouseBenchTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;
        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            Assert.IsNotNull(_boot, "cena da casa sem o bootstrap");
            yield return null;
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Table_OpensTheOrderBench_AndLeaveReturnsToTheWorkshop()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear(); // sem lençóis na oficina
            s.GlassMode = GlassMode.Off; // a mesa não espera o vidro
            s.Accepted = true;
            s.CurrentOrder = "E01";
            s.Orders["E01"] = OrderStage.Measured;
            s.Measured = true;
            s.Panels = PanelsLocation.None;
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;

            _boot.House.Find(RoomIds.Workshop).Station("mesa").Activate();
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            Assert.IsTrue(_boot.BenchOpen, "HTML: GW.station → GW.benchFromHouse");
            Assert.AreEqual("E01", _boot.BenchOrder);
            Assert.IsNotNull(_boot.Bench.Table, "a mesa abriu");
            Assert.AreEqual(_boot.Content.OrderStainedGlass("E01").ToUpperInvariant(), _boot.Bench.Glass.Id);
            Assert.IsTrue(s.BenchOrders["E01"].Seed.HasValue, "o aceitar ou a abertura sorteiam a semente");
            Assert.IsFalse(_boot.House.CameraActive, "a câmera da bancada fica por cima");
            Assert.IsTrue(SceneManager.GetSceneByName("Bench").isLoaded);

            yield return Tap(_keyboard.escapeKey);
            var pause = _boot.Pause;
            Assert.IsTrue(pause.Shown, "HTML: GW.benchPause");
            Assert.IsTrue(pause.BenchMode);
            Assert.IsFalse(pause.ButtonShown(1), "sem o Caderno na bancada (.gwC)");
            Assert.IsTrue(pause.ButtonShown(4));
            Assert.AreEqual("Levantar da mesa", pause.ButtonText(4));

            pause.Press(4);
            Assert.IsFalse(_boot.BenchOpen);
            for (var i = 0; i < 300 && SceneManager.GetSceneByName("Bench").isLoaded; i++) yield return null;
            Assert.IsFalse(SceneManager.GetSceneByName("Bench").isLoaded, "a cena da bancada sai");
            Assert.IsTrue(_boot.House.CameraActive);
            Assert.AreEqual(RoomIds.Workshop, _boot.Navigation.Current);
            Assert.AreEqual(PanelsLocation.None, s.Panels, "levantar não acaba o vitral");
            yield return null;
            Assert.IsNull(_boot.Owner.Top, "a casa volta a responder");
        }
    
        private IEnumerator OpenBoard(string glass = "V02")
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.GlassMode = GlassMode.Off;
            s.ActiveBoard = new GalleryBoard { StainedGlass = glass, Cut = "classico", Size = 48, Scale = "real", Pieces = 48, Value = 100 };
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            _boot.House.Find(RoomIds.Workshop).Station("mesa").Activate();
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            Assert.IsTrue(_boot.BenchOpen, "HTML: NV.galMesa");
        }

        [UnityTest]
        public IEnumerator GalleryBoard_OpensTheBench_AndKeepsTheTable()
        {
            yield return OpenBoard();
            var s = _boot.State;
            Assert.AreSame(s.ActiveBoard, _boot.BenchBoard);
            Assert.IsNull(_boot.BenchOrder);
            Assert.AreEqual("V02", _boot.Bench.Glass.Id);
            Assert.IsNull(_boot.Bench.Cutting, "a prancha não passa pela mesa de corte");
            _boot.Bench.Table.Pieces[0].Placed = true;

            _boot.CloseBench();
            Assert.IsNull(_boot.BenchBoard);
            Assert.IsNotNull(s.GalleryTables[s.ActiveBoard.Key].Table, "HTML: ftq_guardarMesaLivre");
            Assert.AreEqual(BoardStage.Card, s.ActiveBoard.Stage);
            for (var i = 0; i < 300 && SceneManager.GetSceneByName("Bench").isLoaded; i++) yield return null;

            _boot.OpenGalleryTable();
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            Assert.IsTrue(_boot.Bench.Table.Pieces[0].Placed, "volta ao mesmo ponto");
            _boot.RestartBench();
            Assert.IsFalse(_boot.Bench.Table.Pieces[0].Placed, "Recomeçar abre do zero");
        }

        [UnityTest]
        public IEnumerator GalleryBoard_Finished_AsksForTheCrate()
        {
            yield return OpenBoard();
            var s = _boot.State;
            _boot.FinishBench();
            Assert.IsFalse(_boot.BenchOpen);
            Assert.AreEqual(BoardStage.Built, s.ActiveBoard.Stage);
            Assert.IsFalse(s.Built, "não mexe na encomenda");
            CollectionAssert.IsEmpty(s.GalleryTables);
            Assert.IsTrue(_boot.Confirm.Shown, "HTML: NV.galCartao");
            yield return new WaitForSecondsRealtime(.5f);
            yield return Tap(_keyboard.enterKey);
            Assert.IsFalse(_boot.Confirm.Shown);
            Assert.AreEqual(RoomIds.Yard, _boot.Navigation.Current, "HTML: NV.galIrCaixote");
            yield return null;
            Assert.IsNull(_boot.Owner.Top);
        }

        [UnityTest]
        public IEnumerator GalleryBoard_WithAnOrderInProduction_GoesBackToTheFolder()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.GlassMode = GlassMode.Off;
            s.ActiveBoard = new GalleryBoard { StainedGlass = "V02", Cut = "classico", Size = 48, Scale = "real", Pieces = 48 };
            s.Accepted = true;
            s.CurrentOrder = "E01";
            s.Orders["E01"] = OrderStage.Accepted;
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            _boot.House.Find(RoomIds.Workshop).Station("mesa").Activate();
            yield return null;
            Assert.IsNull(s.ActiveBoard, "HTML: NV.galCede");
            Assert.IsFalse(_boot.BenchOpen);
        }

        [UnityTest]
        public IEnumerator FinishedOrder_IsBuilt_AndTheHouseSendsItToTheCrate()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.Sheets["cav"] = 1;
            s.GlassMode = GlassMode.Off;
            s.Accepted = true;
            s.CurrentOrder = "E01";
            s.Orders["E01"] = OrderStage.Measured;
            s.Measured = true;
            s.Panels = PanelsLocation.None;
            var level = s.ToolLevel;
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            _boot.OpenBench();
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            Assert.IsTrue(_boot.BenchOpen);

            _boot.FinishBench(); // HTML: __gwHook.benchDone(e), 650 ms depois do polimento
            Assert.IsFalse(_boot.BenchOpen);
            Assert.IsTrue(s.Built);
            Assert.AreEqual(PanelsLocation.Table, s.Panels);
            Assert.AreEqual(OrderStage.Built, s.Orders["E01"]);
            Assert.AreEqual(level + 1, s.ToolLevel, "de.ferrNiv++");
            Assert.AreEqual(0, s.Sheets["cav"], "v7 BUG-1");
            Assert.AreEqual(RoomIds.Workshop, _boot.Navigation.Current);
            var panels = _boot.PanelCountText(Glasswright.Core.Windows.WindowPanels.Count(
                _boot.Content.StainedGlassShape("V01").Height));
            StringAssert.StartsWith("<b>Vitral montado.</b> " + panels + " sobre o cartão.", _boot.Reading.Active?.Body.GetLocalizedString());
            Assert.IsTrue(_boot.Confirm.Shown, "HTML: NV.nextStep, o cartão do próximo passo");
            yield return new WaitForSecondsRealtime(0.5f); // o cartão só aceita depois de um instante
            yield return Tap(_keyboard.enterKey);
            Assert.IsFalse(_boot.Confirm.Shown);
            Assert.AreEqual(PanelsLocation.Yard, s.Panels, "Levar ao caixote: NV.cavIr");
            Assert.AreEqual(RoomIds.Yard, _boot.Navigation.Current);
            for (var i = 0; i < 300 && SceneManager.GetSceneByName("Bench").isLoaded; i++) yield return null;
            Assert.IsFalse(SceneManager.GetSceneByName("Bench").isLoaded);
        }

        [UnityTest]
        public IEnumerator BenchPause_RestartsTheWindow_AfterConfirming()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.GlassMode = GlassMode.Off;
            s.Accepted = true;
            s.CurrentOrder = "E01";
            s.Orders["E01"] = OrderStage.Measured;
            s.Measured = true;
            s.Panels = PanelsLocation.None;
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            _boot.OpenBench();
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            var table = _boot.Bench.Table;
            var seed = s.BenchOrders["E01"].TableSeed;

            yield return Tap(_keyboard.escapeKey);
            var pause = _boot.Pause;
            Assert.IsTrue(pause.ButtonShown(5), "HTML: .gwB na bancada");
            Assert.AreEqual("Recomeçar vitral", pause.ButtonText(5));
            StringAssert.Contains(" de " + table.Pieces.Count, pause.MetaText, "HTML: B-17, bc.done de bc.n");

            pause.Press(5);
            Assert.IsTrue(pause.ConfirmShown, "HTML: #gwPause.conf");
            Assert.AreEqual("Recomeçar o vitral? As peças voltam para a bandeja e a montagem começa do zero.",
                pause.ConfirmText);
            Assert.AreEqual("Cancelar", pause.ConfirmButtonText(1));
            pause.PressConfirm(false);
            Assert.IsFalse(pause.ConfirmShown, "rec-nao");
            Assert.IsTrue(pause.Shown);

            pause.Press(5);
            pause.PressConfirm(true);
            Assert.IsFalse(pause.Shown);
            Assert.IsTrue(_boot.BenchOpen, "recomeçar não sai da mesa");
            Assert.AreNotSame(table, _boot.Bench.Table, "a mesa abre do zero");
            Assert.AreNotEqual(seed, s.BenchOrders["E01"].TableSeed, "HTML: F.sementeMesa = e5()");
        }

        [UnityTest]
        public IEnumerator HousePause_HidesTheBenchButtons()
        {
            yield return LoadScene();
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(_boot.Pause.Shown);
            Assert.IsFalse(_boot.Pause.ButtonShown(5));
            Assert.IsFalse(_boot.Pause.ButtonShown(4));
        }

        [UnityTest]
        public IEnumerator Bench_ReadsAndKeepsEverythingInTheHouseState()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.GlassMode = GlassMode.Off;
            s.Accepted = true;
            s.CurrentOrder = "E01";
            s.Orders["E01"] = OrderStage.Measured;
            s.Measured = true;
            s.Panels = PanelsLocation.None;
            s.ToolLevel = 1;
            s.OwnedTools.Add("L04");
            s.OwnedTools.Add("L05");
            s.PackagesMailed.Add("L04");
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            _boot.OpenBench();
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            var bench = _boot.Bench;

            Assert.AreSame(s, bench.IntroState, "HTML: f.s");
            CollectionAssert.AreEqual(new[] { "L04", "L05" }, bench.OwnedTools, "HTML: f.tem");
            Assert.AreEqual(1, bench.ToolLevel, "HTML: de.ferrNiv");
            Assert.IsTrue(bench.ToolIntroOn, "HTML: ftxQ");
            Assert.IsTrue(bench.ToolTutorial, "HTML: ftxTut na primeira encomenda");
            Assert.IsFalse(bench.ClockShown, "HTML: J1, só com a economia dos recordes");
            Assert.AreSame(s.GestureHandsDone, bench.GestureHandsDone);

            // HTML: b = M2[enc].titulo e y = B3[cliente].nome · corte · peças; na mesa de corte, o mesmo título.
            var bar = Object.FindAnyObjectByType<BenchTopBarView>();
            var cutting = Object.FindAnyObjectByType<CuttingTableView>();
            StringAssert.StartsWith("A janela da cozinha · ", cutting.TextOf("cut-subtitle"));
            Assert.IsNotNull(cutting.SwatchOf(0), "HTML: textura(x, …, 54, 54), a folha de vidro na amostra");
            OptionsFlow.SetOption(s, _boot.Content, "oficio.corte", "automatica");
            _boot.RestartBench();
            for (var i = 0; i < 30 && bar.TextOf("topo-title") == null; i++) yield return null;
            Assert.AreEqual("A janela da cozinha", bar.TextOf("topo-title"));
            StringAssert.EndsWith(" · Pelo chumbo · " + bench.Table.Pieces.Count + " peças", bar.TextOf("topo-line"));
            StringAssert.StartsWith("Lucy", bar.TextOf("topo-line"));

            // D11 · o segredo achado na mesa abre a conquista na casa, que confere a cada quadro.
            Assert.IsFalse(s.Achievements.ContainsKey(AchievementId.FoundInTheGlass));
            bench.Secret.Record(bench.IntroState, bench.Glass.Id, "classico", TableSecret.ByLight);
            yield return null;
            Assert.IsTrue(s.Secrets.ContainsKey(bench.Glass.Id));
            Assert.IsTrue(s.Achievements.ContainsKey(AchievementId.FoundInTheGlass), "HTML: Y0, segredo");
        }

        [UnityTest]
        public IEnumerator LeavingTheTable_KeepsTheWork_AndRestartClearsIt()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.GlassMode = GlassMode.Off;
            s.Accepted = true;
            s.CurrentOrder = "E01";
            s.Orders["E01"] = OrderStage.Measured;
            s.Measured = true;
            s.Panels = PanelsLocation.None;
            OptionsFlow.SetOption(s, _boot.Content, "oficio.corte", "automatica");
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            _boot.OpenBench();
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            var table = _boot.Bench.Table;
            var before = 0;
            foreach (var p in table.Pieces) if (p.Placed) before++;
            var placed = 0;
            foreach (var p in table.Pieces)
                if (!p.Placed && placed < 5)
                {
                    table.PlaceDirect(p);
                    placed++;
                }
            table.FinishMotion();
            yield return null;

            _boot.CloseBench();
            for (var i = 0; i < 300 && SceneManager.GetSceneByName("Bench").isLoaded; i++) yield return null;
            Assert.IsNotNull(s.BenchOrders["E01"].Table, "HTML: sair → b1");
            var bytes = Glasswright.Persistence.SaveSerializer.Default.Serialize(s);
            Assert.AreEqual(table.Pieces.Count, Glasswright.Persistence.SaveSerializer.Default.Deserialize(bytes)
                .BenchOrders["E01"].Table.Pieces.Count, "a mesa vai no save");

            _boot.OpenBench();
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            var again = _boot.Bench.Table;
            Assert.AreNotSame(table, again);
            for (var i = 0; i < table.Pieces.Count; i++)
            {
                Assert.AreEqual(table.Pieces[i].Placed, again.Pieces[i].Placed);
                Assert.Less(Unity.Mathematics.math.distance(table.Pieces[i].Position, again.Pieces[i].Position), .08);
            }

            _boot.RestartBench();
            var fresh = 0;
            foreach (var p in _boot.Bench.Table.Pieces) if (p.Placed) fresh++;
            Assert.AreEqual(before, fresh, "HTML: za, a mesa volta ao começo");
            _boot.CloseBench();
            for (var i = 0; i < 300 && SceneManager.GetSceneByName("Bench").isLoaded; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator Options_ReachTheTable_AndTheSolderRunsByItself()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.GlassMode = GlassMode.Off;
            s.Accepted = true;
            s.CurrentOrder = "E02";
            s.Orders["E02"] = OrderStage.Measured;
            s.Measured = true;
            s.Panels = PanelsLocation.None;
            foreach (var (id, value) in new[]
                     {
                         ("oficio.solda", "automatica"), ("oficio.polimento", "pular"), ("oficio.corte", "automatica"),
                         ("mesa.contador", "desligado"),
                     })
                OptionsFlow.SetOption(s, _boot.Content, id, value);
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            _boot.OpenBench();
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            var bench = _boot.Bench;
            Assert.IsNull(Object.FindAnyObjectByType<CuttingTableView>().Table, "HTML: oficio.corte, a casa corta");
            Assert.IsFalse(bench.CounterOption);

            // Recomeçar mantém o que já estava limpo (HTML: za, sujeiraMantida).
            var dirty = bench.Table.CurrentDirt().Count;
            Assert.Greater(dirty, 0, "a E02 chega com folhas sujas");
            foreach (var p in bench.Table.Pieces) p.Dirt?.CleanAll();
            var cleaned = bench.Table.CurrentDirt();
            _boot.RestartBench();
            CollectionAssert.AreEquivalent(cleaned, bench.Table.CurrentDirt(), "o limpo continua limpo");

            var table = bench.Table;
            foreach (var p in table.Pieces) table.PlaceDirect(p);
            table.FinishMotion();
            var start = Time.realtimeSinceStartupAsDouble;
            while (bench.Solder == null && Time.realtimeSinceStartupAsDouble - start < 8) yield return null;
            Assert.IsNotNull(bench.Solder);
            Assert.IsTrue(bench.Solder.Automatic);
            Assert.IsFalse(s.FirstSolderDone);
            Time.timeScale = 8;
            start = Time.realtimeSinceStartupAsDouble;
            while (_boot.BenchOpen && Time.realtimeSinceStartupAsDouble - start < 20) yield return null;
            Time.timeScale = 1;
            Assert.IsFalse(_boot.BenchOpen, "sem polimento, a solda acaba a encomenda");
            Assert.IsTrue(s.FirstSolderDone, "HTML: cs, flags.primeiraSolda = false");
            Assert.AreEqual(OrderStage.Built, s.Orders["E02"]);
            for (var i = 0; i < 300 && SceneManager.GetSceneByName("Bench").isLoaded; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator CornerButton_LeavesTheTable()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.GlassMode = GlassMode.Off;
            s.Accepted = true;
            s.CurrentOrder = "E01";
            s.Orders["E01"] = OrderStage.Measured;
            s.Measured = true;
            s.Panels = PanelsLocation.None;
            var back = _boot.BenchBack;
            Assert.IsFalse(back.Shown, "só com #gwHost.bench");
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            _boot.OpenBench();
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            Assert.IsTrue(back.Shown);
            Assert.AreEqual("\u2191 Levantar da mesa", back.Text);

            back.Click();
            Assert.IsFalse(_boot.BenchOpen, "HTML: GW.closeBench(!1)");
            Assert.IsFalse(back.Shown);
            Assert.AreEqual(PanelsLocation.None, s.Panels);
            for (var i = 0; i < 300 && SceneManager.GetSceneByName("Bench").isLoaded; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator TableWithPanels_CarriesThemToTheYard()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.GlassMode = GlassMode.Off;
            s.Accepted = true;
            s.CurrentOrder = "E01";
            s.Orders["E01"] = OrderStage.Built;
            s.Measured = true;
            s.Built = true;
            s.Panels = PanelsLocation.Table;
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            var table = _boot.House.Find(RoomIds.Workshop).Station("mesa");
            Assert.AreEqual(StationVerb.TakeToTheCrate, StationVerbs.For(s, _boot.Content, RoomIds.Workshop, "mesa"));

            table.Activate();
            yield return null;
            Assert.IsFalse(_boot.BenchOpen, "com os painéis prontos a mesa não abre a bancada");
            Assert.AreEqual(PanelsLocation.Yard, s.Panels, "HTML: NV.cavIr, de.panels = \"patio\"");
            Assert.IsTrue(s.Lit);
            Assert.AreEqual(RoomIds.Yard, _boot.Navigation.Current);
            Assert.AreSame(_boot.House.Find(RoomIds.Yard).Station("caixote"), _boot.Input.Focused, "St.go(\"patio\", { focus: \"caixote\" })");
        }
    }
}
