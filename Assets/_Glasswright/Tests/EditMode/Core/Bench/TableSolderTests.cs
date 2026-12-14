using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D06 · o gesto da solda (HTML: baixo, mover, cima, _gwSolta, _gwSenta, _gwFechaSe, atualizar e _terminar do
    /// GWSoldaInstall), contra o golden bench-solder-gesture.json: a solda real do HTML dirigida por roteiros, em
    /// quadros de 1/60 s. Cada passo é repetido aqui e o estado conferido, com os avisos (chips) pelos eventos.
    /// </summary>
    public sealed class TableSolderTests
    {
        private const double Tolerance = 1e-6;

        private static JObject GoldenFile => Golden.File("bench-solder-gesture");

        public static IEnumerable<TestCaseData> Cases() =>
            ((JArray)GoldenFile["cases"]!).Select(c =>
                new TestCaseData((string)c["name"]).SetName("Steps_" + (string)c["name"] + "_MatchHtml"));

        private static double2 Point(JToken t) => new double2((double)t[0]!, (double)t[1]!);

        private static SolderState State(string html) => html switch
        {
            "esperando" => SolderState.Waiting,
            "auto" => SolderState.Auto,
            "luz" => SolderState.Light,
            "fim" => SolderState.End,
            _ => throw new AssertionException("estado: " + html),
        };

        private static SolderGrade? Grade(JToken q) => (string)q switch
        {
            null => null,
            "limpo" => SolderGrade.Clean,
            "boa" => SolderGrade.Good,
            var other => throw new AssertionException("q: " + other),
        };

        // O chip que o HTML mostra para cada evento (o texto do info distingue o aviso do toque curto).
        private static List<string> Chips(JArray chips) => chips.Select(c => (string)c[1] == "info"
            ? (((string)c[0]).StartsWith("segure") ? "toque" : "fora")
            : (string)c[1]).ToList();

        [TestCaseSource(nameof(Cases))]
        public void Steps(string name)
        {
            var c = (JObject)((JArray)GoldenFile["cases"]!).First(t => (string)t["name"] == name);
            var dt = (double)GoldenFile["dt"]!;
            var glass = HtmlWindows.Get((string)c["window"]);
            var plan = SolderJoints.Plan(glass, (int)c["pieces"]!, (bool)c["short"]!);
            var solder = new TableSolder(plan, (string)c["mode"] == "automatica", (bool)c["click"]!,
                (bool)c["tutorial"]!, GestureTime.Normal);
            var manual = (string)c["mode"] != "automatica" && !(bool)c["click"]!;

            var chips = new List<string>();
            var ended = 0;
            solder.Missed += (_, hint) => { if (hint) chips.Add("fora"); };
            solder.TooShort += _ => chips.Add("toque");
            solder.Failed += (_, g) => chips.Add(g == SolderGrade.Little ? "pouca" : "escorreu");
            solder.Seated += (_, g) => { if (manual) chips.Add(g == SolderGrade.Clean ? "limpa" : "boa"); };
            solder.Ended += () => ended++;

            var steps = (JArray)c["steps"]!;
            for (var i = 0; i < steps.Count; i++)
            {
                var s = (JObject)steps[i];
                var at = $"passo {i} ({s["op"]})";
                chips.Clear();
                bool? down = null, key = null;
                switch ((string)s["op"])
                {
                    case "move":
                        solder.Move(new double2((double)s["x"]!, (double)s["y"]!));
                        break;
                    case "down":
                        down = solder.Press(new double2((double)s["x"]!, (double)s["y"]!));
                        break;
                    case "up":
                        solder.Release();
                        break;
                    case "key":
                        key = Key(solder, (string)s["code"], (bool)s["press"]!, (bool)s["repeat"]!);
                        break;
                    default:
                        for (var k = 0; k < (int)s["n"]!; k++) solder.Update(dt);
                        break;
                }

                var a = (JObject)s["after"]!;
                Assert.AreEqual(State((string)a["state"]), solder.State, at + " estado");
                Assert.AreEqual((double)a["t"]!, solder.Time, Tolerance, at + " t");
                Assert.AreEqual((int)a["seq"]!, solder.Sequence, at + " seq");
                if (a["held"]!.Type == JTokenType.Null) Assert.IsNull(solder.Held, at + " seg");
                else
                {
                    Assert.AreSame(plan.Keys[(int)a["held"]![0]!], solder.Held, at + " seg");
                    Assert.AreEqual((double)a["held"]![1]!, solder.HeldTime, Tolerance, at + " seg.t");
                }
                Assert.AreEqual((int)a["hover"]!, Index(plan, solder.Hover), at + " hover");
                Assert.AreEqual((int)a["target"]!, Index(plan, solder.Target), at + " alvo");
                Assert.AreEqual((int)a["focus"]!, Index(plan, solder.Focus), at + " foco");
                if (key != null) Assert.AreEqual((bool)a["key"]!, key.Value, at + " teclaChave");
                if (a["pointer"]!.Type == JTokenType.Null) Assert.IsNull(solder.Pointer, at + " ptr");
                else AssertPoint(Point(a["pointer"]!), solder.Pointer!.Value, at + " ptr");
                AssertOptional(a["cascade"]!, solder.Cascade, at + " casc");
                Assert.AreEqual((double)a["light"]!, solder.Light, Tolerance, at + " luz");
                AssertOptional(a["endTime"]!, solder.EndTime, at + " tFim");
                AssertOptional(a["returnTime"]!, solder.ReturnTime, at + " tVolta");
                AssertPoint(Point(a["iron"]!), solder.Iron, at + " ferro");
                if (a["lightCenter"]!.Type == JTokenType.Null) Assert.IsNull(solder.LightCenter, at + " luzC");
                else AssertPoint(Point(a["lightCenter"]!), solder.LightCenter!.Value, at + " luzC");
                Assert.AreEqual((bool)a["tutorial"]!, solder.TutorialActive, at + " tutorial");
                Assert.AreEqual((int)a["ended"]!, ended, at + " aoFim");
                if (down != null) Assert.AreEqual((bool)a["down"]!, down.Value, at + " baixo");
                CollectionAssert.AreEqual(Chips((JArray)a["chips"]!), chips, at + " chips");
                CheckTutorial(a, solder, at);

                var keys = (JArray)a["keys"]!;
                for (var k = 0; k < keys.Count; k++)
                {
                    var e = keys[k];
                    var j = plan.Keys[k];
                    Assert.AreEqual((double)e[0]!, j.Age, Tolerance, $"{at} chave {k} t");
                    Assert.AreEqual(Grade(e[1]!), j.Grade, $"{at} chave {k} q");
                    Assert.AreEqual((int)e[2]!, j.Errors, $"{at} chave {k} err");
                    Assert.AreEqual((double)e[3]!, j.Dirt, Tolerance, $"{at} chave {k} suj");
                    Assert.AreEqual((bool?)e[4], j.FirstTry, $"{at} chave {k} prim");
                }
                var rest = (JArray)a["rest"]!;
                for (var k = 0; k < rest.Count; k++)
                {
                    Assert.AreEqual((double)rest[k][0]!, plan.Rest[k].Age, Tolerance, $"{at} resto {k} t");
                    Assert.AreEqual(Grade(rest[k][1]!), plan.Rest[k].Grade, $"{at} resto {k} q");
                }
            }
        }

        // HTML: _gwTutSet e _gwUI, o passo do tutorial, o bilhete da Ada na tela e a barra de dicas.
        private static void CheckTutorial(JObject a, TableSolder solder, string at)
        {
            var tut = a["tut"]!;
            var step = tut.Type == JTokenType.Null ? SolderTutorialStep.None : TutorialStep((string)tut[0]);
            Assert.AreEqual(step, solder.TutorialStep, at + " passo do tutorial");
            var note = a["note"]!;
            var final = step == SolderTutorialStep.Clean || step == SolderTutorialStep.Good;
            if (note.Type == JTokenType.Null) Assert.IsFalse(solder.TutorialNoteShown, at + " sem bilhete");
            else
            {
                // O bilhete final sai por um setTimeout de 4,2 s do relógio, que o extrator síncrono não deixa correr;
                // no porte ele conta o tempo da solda.
                if (!final || solder.TutorialNoteAge < TableSolder.TutorialNoteStay)
                    Assert.IsTrue(solder.TutorialNoteShown, at + " bilhete");
                Assert.AreEqual((string)note[0], NotePt(step), at + " texto do bilhete");
                Assert.AreEqual((string)note[1], KeyPt(step, solder.TutorialKeyboard),
                    at + " tecla do bilhete");
            }
            var hints = (JArray)a["hints"]!;
            var expected = hints.Count == 0 ? SolderHints.None : hints.Count == 1 ? SolderHints.Click : SolderHints.Gesture;
            Assert.AreEqual(expected, solder.Hints, at + " dicas");
            if (expected == SolderHints.Click)
                Assert.AreEqual("Clique em cada junção marcada", string.Concat(hints[0]), at + " dica do clique");
            if (expected == SolderHints.Gesture)
            {
                CollectionAssert.AreEqual(new[] { "1", "Segure o ferro na junção" }, hints[0].Select(x => (string)x));
                CollectionAssert.AreEqual(new[] { "2", "Solte na faixa dourada" }, hints[1].Select(x => (string)x));
                CollectionAssert.AreEqual(new[] { "Setas", "Espaço", "no teclado" }, hints[2].Select(x => (string)x));
            }
        }

        // O bilhete em português (a Localization tem o mesmo na tabela UI).
        private static string NotePt(SolderTutorialStep step) => step switch
        {
            SolderTutorialStep.Approach => "Leve o ferro até a junção que pisca.",
            SolderTutorialStep.Hold => "Agora segure. O estanho vai derretendo e o ponteiro anda.",
            SolderTutorialStep.Release => "Solte quando o ponteiro entrar na faixa dourada.",
            SolderTutorialStep.Tap => "Um toque só não derrete o estanho. Segure o ferro na junção.",
            SolderTutorialStep.Little => "Soltou cedo, ficou pouca solda. De novo, com calma: só solte na faixa dourada.",
            SolderTutorialStep.Runny =>
                "Passou do ponto e escorreu. Não tem problema, a gente refaz: solte na faixa dourada.",
            SolderTutorialStep.Clean => "Isso, gota limpa. As outras são do mesmo jeito.",
            SolderTutorialStep.Good => "Já segura. Mais no meio da faixa, ela sai limpa. As outras são do mesmo jeito.",
            _ => null,
        };

        private static string KeyPt(SolderTutorialStep step, bool keyboard) => step switch
        {
            SolderTutorialStep.Approach => keyboard ? "Setas escolhem a junção" : null,
            SolderTutorialStep.Hold or SolderTutorialStep.Tap => keyboard ? "Segure Espaço" : "Segure o clique",
            SolderTutorialStep.Release => keyboard ? "Solte Espaço na faixa dourada" : "Solte na faixa dourada",
            _ => null,
        };

        private static SolderTutorialStep TutorialStep(string passo) => passo switch
        {
            "-1" => SolderTutorialStep.None,
            "0" => SolderTutorialStep.Approach,
            "1" => SolderTutorialStep.Hold,
            "2" => SolderTutorialStep.Release,
            "toque" => SolderTutorialStep.Tap,
            "pouca" => SolderTutorialStep.Little,
            "escorreu" => SolderTutorialStep.Runny,
            "limpa" => SolderTutorialStep.Clean,
            "boa" => SolderTutorialStep.Good,
            _ => throw new System.ArgumentException(passo),
        };

        private static int Index(SolderPlan plan, SolderJoint j) =>
            j == null ? -1 : plan.Keys.ToList().IndexOf(j);

        private static void AssertPoint(double2 expected, double2 actual, string what)
        {
            Assert.AreEqual(expected.x, actual.x, Tolerance, what + " x");
            Assert.AreEqual(expected.y, actual.y, Tolerance, what + " y");
        }

        private static void AssertOptional(JToken expected, double? actual, string what)
        {
            if (expected.Type == JTokenType.Null) Assert.IsNull(actual, what);
            else Assert.AreEqual((double)expected, actual!.Value, Tolerance, what);
        }

        private static TableSolder Solder(out SolderPlan plan, bool click = false, bool automatic = false)
        {
            plan = SolderJoints.Plan(HtmlWindows.Get("V04"), 48, true);
            return new TableSolder(plan, automatic, click, false, GestureTime.Normal);
        }

        private static void SeatAll(TableSolder solder, SolderPlan plan, int holdFrames)
        {
            foreach (var j in plan.Keys)
            {
                solder.Press(j.Position);
                for (var k = 0; k < holdFrames; k++) solder.Update(1 / 60.0);
                solder.Release();
            }
            for (var k = 0; k < 120; k++) solder.Update(1 / 60.0);
        }

        [Test]
        public void Seal_AllClean_Master()
        {
            // HTML: _terminar, limpos === N → "solda de mestre".
            var solder = Solder(out var plan);
            SolderSeal? seal = null;
            solder.Finished += s => seal = s;
            SeatAll(solder, plan, 60);
            Assert.AreEqual(SolderSeal.Master, seal);
        }

        [Test]
        public void Seal_AllGood_Firm()
        {
            // HTML: _terminar, menos de 70% limpas → "solda firme". 80 quadros = ,889 da volta: boa.
            var solder = Solder(out var plan);
            SolderSeal? seal = null;
            solder.Finished += s => seal = s;
            SeatAll(solder, plan, 80);
            Assert.AreEqual(SolderSeal.Firm, seal);
        }

        [Test]
        public void Seal_Automatic_None()
        {
            // HTML: _terminar, sem selo na solda automática.
            var solder = Solder(out _, automatic: true);
            SolderSeal? seal = null;
            solder.Finished += s => seal = s;
            for (var k = 0; k < 400; k++) solder.Update(1 / 60.0);
            Assert.AreEqual(SolderSeal.None, seal);
        }

        // HTML: teclaChave, as setas escolhem a junta; Espaço, Enter e A seguram e soltam; outra tecla não é da solda.
        private static bool Key(TableSolder solder, string code, bool press, bool repeat)
        {
            switch (code)
            {
                case "ArrowLeft": return solder.Arrow(new int2(-1, 0), press);
                case "ArrowRight": return solder.Arrow(new int2(1, 0), press);
                case "ArrowUp": return solder.Arrow(new int2(0, -1), press);
                case "ArrowDown": return solder.Arrow(new int2(0, 1), press);
                case "Space":
                case "Enter":
                case "KeyA":
                    return press ? solder.KeyPress(repeat) : solder.KeyRelease();
                default: return false;
            }
        }

        [Test]
        public void KeyPress_WithTheKeyboard_MarksTheKeyboardAsUsed()
        {
            var plan = SolderJoints.Plan(HtmlWindows.Get("V04"), 48, true);
            var solder = new TableSolder(plan, false, false, false, GestureTime.Normal);
            Assert.IsFalse(solder.KeyboardUsed);
            Assert.IsTrue(solder.Arrow(new int2(1, 0), true));
            Assert.IsFalse(solder.KeyboardUsed, "as setas só escolhem (HTML: _tecla só no Espaço)");
            Assert.IsTrue(solder.KeyPress(false));
            Assert.IsTrue(solder.KeyboardUsed);
        }

        [TestCase(5, 5, SolderSeal.Master)]
        [TestCase(4, 5, SolderSeal.Clean)]
        [TestCase(3, 5, SolderSeal.Firm)]
        [TestCase(14, 20, SolderSeal.Clean)]
        [TestCase(13, 20, SolderSeal.Firm)]
        public void SealFor_CleanDrops(int clean, int keys, SolderSeal expected)
        {
            // HTML: limpos === N ? mestre : limpos >= N·,7 ? limpa : firme.
            Assert.AreEqual(expected, TableSolder.SealFor(clean, keys));
        }

        [TestCase(-1, false)]
        [TestCase(0, false)]
        [TestCase(3.3, false)]
        [TestCase(3.31, true)]
        public void Due_AfterTheWindowMoment_StartsTheSolder(double completeTime, bool expected)
        {
            // HTML: o passo do montar com completo, m2 > (__gw103jan ? 3,4 : 2,1) e o momento de janela de 3,3 s.
            Assert.AreEqual(expected, TableSolder.Due(completeTime));
        }

        [Test]
        public void Tutorial_FirstSeat_RaisesTutorialFinished()
        {
            // HTML: _gwTutSet("limpa" | "boa"), T.fim = true e flags.gwSoldaTut = true.
            var plan = SolderJoints.Plan(HtmlWindows.Get("V04"), 48, true);
            var solder = new TableSolder(plan, false, false, true, GestureTime.Normal);
            var finished = 0;
            solder.TutorialFinished += () => finished++;
            Assert.AreEqual(2.1, solder.Duration(plan.Keys[0]), 1e-12);
            solder.Press(plan.Keys[0].Position);
            for (var k = 0; k < 120; k++) solder.Update(1 / 60.0);
            solder.Release();
            Assert.AreEqual(1, finished);
            Assert.AreEqual(1.5, solder.Duration(plan.Keys[1]), 1e-12, "depois do tutorial, a volta normal");
        }
    }
}
