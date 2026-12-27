using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Glasswright.App;
using Glasswright.App.House;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Persistence;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Glasswright.PlayMode.Tests.App
{
    /// <summary>
    /// Fase 8 · a demo inteira na cena, do jogo novo ao obrigado, nas três línguas (HTML: tests/v10/auto3.js). O jogador
    /// segue o próximo passo da agenda e aperta Enter em cartas, falas e cartões. Como o roteiro do HTML, enche a estante
    /// de vidro antes das cartas e faz um painel da galeria no primeiro dia livre; a bancada é dada por acabada.
    /// </summary>
    public sealed class CampaignTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/Boot.unity";
        private const int TimeoutMs = 600000;
        private const double StuckSeconds = 25;

        private static readonly Regex BrokenText = new Regex(@"No translation found|\{\d+[^}]*\}");

        private readonly StringBuilder _log = new StringBuilder();
        private readonly HashSet<string> _broken = new HashSet<string>();
        private readonly List<UIDocument> _documents = new List<UIDocument>();

        private MemoryStore _store;
        private HouseBootstrap _boot;
        private Keyboard _keyboard;
        private bool _galleryDone;
        private int _day;
        private string _last;
        private double _lastChange;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _store = new MemoryStore();
            GameBootstrap.ResetStatics();
            GameBootstrap.OpenStore = () => Task.FromResult<ISaveStore>(_store);
            _log.Clear();
            _broken.Clear();
            _galleryDone = false;
            _day = 0;
            _last = null;
        }

        public override void TearDown()
        {
            GameBootstrap.ResetStatics();
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            base.TearDown();
        }

        [UnityTest, Timeout(TimeoutMs)]
        public IEnumerator DaysOneToTen_InPortuguese_EndWith595Shillings() => Play("pt-BR");

        [UnityTest, Timeout(TimeoutMs)]
        public IEnumerator DaysOneToTen_InEnglish_EndWith595Shillings() => Play("en");

        [UnityTest, Timeout(TimeoutMs)]
        public IEnumerator DaysOneToTen_InSpanish_EndWith595Shillings() => Play("es");

        private IEnumerator Play(string locale)
        {
            yield return Boot(locale);
            var s = _boot.State;
            // As etapas de gesto têm testes próprios; aqui a casa as faz. A conversa da visita é jogada em português.
            s.Options[CraftFlow.OptionId(CraftStage.Measure)] = "automatica";
            s.Options[CraftFlow.OptionId(CraftStage.Install)] = "pular";
            s.Options[CraftFlow.OptionId(CraftStage.Putty)] = "automatica";
            if (locale != "pt-BR") s.Options[CraftFlow.OptionId(CraftStage.Visit)] = "automatica";

            _lastChange = Time.realtimeSinceStartupAsDouble;
            while (!_boot.EndingScreen.ThanksShown)
            {
                WatchProgress();
                yield return Step();
                ReadTheScreen();
            }

            Assert.AreEqual(10, s.Day, _log.ToString());
            foreach (var e in _boot.Content.OrderSequence) Assert.AreEqual(OrderStage.Delivered, s.Orders[e], e);
            Assert.AreEqual(595, s.Coins, _log.ToString());
            // Golden/flow-trace.json: os dias de despacho da jogada real do HTML.
            CollectionAssert.AreEqual(new[] { 1, 2, 4, 5, 7, 9 }, DispatchDays(s));
            Assert.AreEqual(0, GuidanceRules.Incoherences(s, _boot.Content).Count);
            Assert.AreEqual(locale, LocalizationSettings.SelectedLocale.Identifier.Code);
            CollectionAssert.IsEmpty(_broken, "texto sem tradução ou sem o argumento");

            var saving = _boot.SaveNow();
            while (!saving.IsCompleted) yield return null;
            yield return Boot(locale);
            Assert.AreNotSame(s, _boot.State);
            Assert.AreEqual((10, 595, true), (_boot.State.Day, _boot.State.Coins, _boot.State.End), "o fim fica gravado");
        }

        private IEnumerable<int> DispatchDays(GameState s)
        {
            foreach (var e in _boot.Content.OrderSequence) yield return s.DispatchDay[e];
        }

        private IEnumerator Boot(string locale)
        {
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(locale);
            _boot = null;
            GameBootstrap.OpenStore = () => Task.FromResult<ISaveStore>(_store);
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            for (var i = 0; i < 600 && _boot == null; i++)
            {
                yield return null;
                _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            }
            Assert.IsNotNull(_boot, "a Boot não abriu a casa");
            yield return null;
        }

        // Um passo do jogador, conforme o que está na tela.
        private IEnumerator Step()
        {
            var end = _boot.EndingScreen;
            if (end.FinaleShown)
            {
                // Segurar Enter pula a cena das seis janelas.
                Press(_keyboard.enterKey);
                for (var i = 0; i < 2000 && end.FinaleShown; i++) yield return null;
                Release(_keyboard.enterKey);
                yield return null;
                yield break;
            }
            if (_boot.Confirm.Shown)
            {
                yield return Answer();
                yield break;
            }
            if (_boot.BenchOpen)
            {
                _boot.FinishBench();
                yield return Wait(.1f);
                yield break;
            }
            if (_boot.Owner.Top != null)
            {
                yield return Enter();
                yield break;
            }
            var next = GuidanceRules.NextStep(_boot.State, _boot.Content).Kind;
            if (_boot.Navigation.Screen == ScreenIds.Map)
            {
                if (next == NextStepKind.MeasureWindow || next == NextStepKind.InstallWindow)
                    _boot.TapMapPin(_boot.State.CurrentOrder);
                else _boot.GoBack();
                yield return Wait(.1f);
                yield break;
            }
            if (_boot.Navigation.Screen != null)
            {
                if (_boot.Navigation.Screen == ScreenIds.Mail) FillTheRack();
                yield return Enter();
                yield break;
            }
            // De manhã, quem bate à porta espera a casa livre por até 1 s; o fim da demo também.
            var quiet = _boot.State.Day != _day || GuidanceRules.AllDelivered(_boot.State, _boot.Content) ? 1.2f : .1f;
            _day = _boot.State.Day;
            for (var t = 0f; t < quiet; t += Time.unscaledDeltaTime)
            {
                if (_boot.Owner.Top != null) yield break;
                yield return null;
            }
            if (GuidanceRules.AllDelivered(_boot.State, _boot.Content) && _boot.State.Mail.Count == 0) yield break;
            Act(next);
            yield return Wait(.1f);
        }

        // Quase sempre o sim segue o jogo; "nada chega amanhã" vira a folha no não, e o bilhete da Ada oferece as opções no sim.
        private IEnumerator Answer()
        {
            yield return Wait(.4f);
            var no = _boot.Confirm.NoText == _boot.TurnAnywayText || _boot.Confirm.OkText == _boot.CraftNoteOptionsText;
            if (_boot.Confirm.OkText != null && _boot.Confirm.FocusIndex != (no ? 1 : 0)) yield return Tap(_keyboard.rightArrowKey);
            yield return Tap(_keyboard.enterKey);
        }

        private void Act(NextStepKind next)
        {
            var s = _boot.State;
            switch (next)
            {
                case NextStepKind.OpenOrderLetter:
                case NextStepKind.ReadMail:
                    FillTheRack();
                    Use(RoomIds.Shop, "cor");
                    break;
                case NextStepKind.MeasureWindow:
                case NextStepKind.InstallWindow:
                    Use(RoomIds.Shop, "porta");
                    break;
                case NextStepKind.BuildOnTable:
                case NextStepKind.CarryPanelsToYard:
                    Use(RoomIds.Workshop, "mesa");
                    break;
                case NextStepKind.PackAndShip:
                case NextStepKind.PackAndLoad:
                case NextStepKind.DispatchWithTobin:
                case NextStepKind.CarryGalleryToCrate:
                    Use(RoomIds.Yard, "caixote");
                    break;
                case NextStepKind.BuildGalleryBoard:
                    _boot.Navigation.Enter(RoomIds.Workshop);
                    _boot.OpenGalleryTable();
                    break;
                case NextStepKind.ShipGalleryToBath:
                    Use(RoomIds.Yard, "carroca");
                    break;
                case NextStepKind.TurnPage:
                    if (!_galleryDone && s.GalleryUnlocked && GuidanceRules.IsFreeDay(s, _boot.Content))
                    {
                        _galleryDone = true;
                        GalleryFlow.Take(s, _boot.Content, new BoardRequest("V02", "classico", 108, "real"), quickOrderIfShort: false);
                        break;
                    }
                    _boot.Navigation.Enter(RoomIds.Shop);
                    _boot.ProposeDayTurn();
                    break;
                default:
                    Assert.Fail($"passo sem ação no roteiro: {next}\n{_log}");
                    break;
            }
        }

        private void Use(string room, string station)
        {
            if (_boot.Navigation.Current != room) _boot.Navigation.Enter(room);
            _boot.House.Find(room).Station(station).Activate();
        }

        // HTML: __blk.vidCheat, 9 m² por família antes de cada aceite.
        private void FillTheRack()
        {
            if (_boot.State.Glass == null) return;
            foreach (var f in GlassFlow.Families) _boot.State.Glass.Stock.Set(f, 9);
        }

        // Dois cliques a menos de 220 ms contam como um só (A05).
        private IEnumerator Enter()
        {
            yield return Tap(_keyboard.enterKey);
            yield return Wait(.25f);
        }

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        private static IEnumerator Wait(float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        private void WatchProgress()
        {
            var s = _boot.State;
            var now = $"dia {s.Day} · {s.Coins} xelins · {GuidanceRules.NextStep(s, _boot.Content).Kind} {s.CurrentOrder} {s.Panels} · " +
                      $"correio {s.Mail.Count} · {_boot.Navigation.Current}/{_boot.Navigation.Screen} · {_boot.Owner.Top} · " +
                      $"pergunta {_boot.Confirm.Shown}";
            var clock = Time.realtimeSinceStartupAsDouble;
            if (now != _last)
            {
                _last = now;
                _lastChange = clock;
                _log.AppendLine(now);
                return;
            }
            if (clock - _lastChange < StuckSeconds) return;
            var tail = _log.ToString();
            Assert.Fail($"o jogo parou aqui; foco {_boot.Input.Focused?.name}, fala {_boot.Reading.Active?.Body?.GetLocalizedString()}\n" +
                        tail.Substring(Mathf.Max(0, tail.Length - 1200)));
        }

        private void ReadTheScreen()
        {
            _documents.Clear();
            _documents.AddRange(Object.FindObjectsByType<UIDocument>());
            foreach (var d in _documents)
                d.rootVisualElement?.Query<TextElement>().ForEach(t =>
                {
                    if (!string.IsNullOrEmpty(t.text) && BrokenText.IsMatch(t.text)) _broken.Add($"{d.name}/{t.name}: {t.text}");
                });
        }
    }
}
