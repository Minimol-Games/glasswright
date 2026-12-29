using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Framework.Input;
using Glasswright.Framework.Legibility;
using Glasswright.Framework.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// E11 · as Opções pela pausa: as abas, a troca dos valores pelas teclas, a ajuda, a volta à casa e, na bancada, a mesa
    /// com as opções novas e surda às teclas enquanto a tela está aberta (HTML: T10).
    /// </summary>
    public sealed class HouseOptionsTests : InputTestFixture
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

        private const int PauseOptions = 6;

        [UnityTest]
        public IEnumerator PauseOptions_KeysChangeValuesAndTabs_AndEscGoesBackToTheHouse()
        {
            yield return LoadScene();
            _boot.OpenPause();
            Assert.AreEqual("Op\u00E7\u00F5es", _boot.Pause.ButtonText(PauseOptions));
            _boot.Pause.Press(PauseOptions);
            var view = _boot.OptionsScreen;
            Assert.IsTrue(view.Shown);
            Assert.IsFalse(_boot.Pause.Shown);
            Assert.AreEqual("Conversa na visita", view.Page.Rows[0].Name);
            CollectionAssert.AreEqual(new[] { "Eu fa\u00E7o", "A casa faz" }, view.Page.Rows[0].Values);
            Assert.AreEqual("Conversa na visita", view.Page.HelpName);
            yield return null;
            yield return null;
            Assert.AreEqual(InputLayer.Pause, _boot.Owner.Top, "a casa não responde por baixo");

            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(1, view.Page.Rows[1].Value);
            Assert.IsTrue(CraftFlow.IsAuto(_boot.State, CraftStage.Measure), "a medição passa para a casa");

            yield return Tap(_keyboard.eKey);
            Assert.AreEqual(1, view.Page.Tab);
            Assert.AreEqual("Mesa de luz", view.Page.Rows[0].Name);
            for (var i = 0; i < 9; i++) yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual("Lupa", view.Page.HelpName);
            StringAssert.StartsWith("A oficina ainda n\u00E3o tem", view.Page.Missing);
            Assert.AreEqual(1, view.Page.Rows[9].Dimmed);

            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(view.Shown);
            yield return null;
            Assert.IsFalse(_boot.Pause.Shown, "HTML: NV.resume, direto à casa");
            Assert.IsNull(_boot.Owner.Top);
        }

        [UnityTest]
        public IEnumerator Accessibility_ColorAndMotion_ApplyAtOnce_AndTheBrightnessLeavesTheHousePanelsAlone()
        {
            yield return LoadScene();
            _boot.OpenPause();
            _boot.Pause.Press(PauseOptions);
            var view = _boot.OptionsScreen;
            yield return null;
            yield return null;
            Assert.IsFalse(ScreenCorrectionGlobals.CorrectsImage);
            Assert.IsFalse(HasFilter(view), "sem correção, sem filtro");

            yield return Tap(_keyboard.eKey);
            yield return Tap(_keyboard.eKey);
            for (var i = 0; i < 5; i++) yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual("Correção de cor (daltonismo)", view.Page.HelpName);
            CollectionAssert.AreEqual(new[] { "Nenhum", "Protanopia", "Deuteranopia", "Tritanopia" }, view.Page.Rows[5].Values);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual("protan", _boot.State.Options[OptionsCatalog.ColorCorrection]);
            Assert.IsTrue(_boot.ShownCorrection.CorrectsColor, "vale na hora");
            Assert.IsTrue(ScreenCorrectionGlobals.CorrectsImage);
            Assert.AreEqual(0.4789f, Shader.GetGlobalVector("_GwCorrectionG").x, 1e-6);
            Assert.IsTrue(HasFilter(view), "e nos painéis");
            yield return Tap(_keyboard.leftArrowKey);
            Assert.IsFalse(HasFilter(view));

            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual("Movimento reduzido", view.Page.HelpName);
            Assert.IsFalse(_boot.Characters.ReducedMotion);
            yield return Tap(_keyboard.leftArrowKey);
            Assert.IsTrue(_boot.Characters.ReducedMotion);
            Assert.IsTrue(_boot.GlassCo.ReducedMotion);

            yield return Tap(_keyboard.eKey);
            Assert.AreEqual("Brilho", view.Page.Rows[2].Name);
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(1.1, _boot.ShownCorrection.Brightness, 1e-9);
            Assert.IsTrue(ScreenCorrectionGlobals.CorrectsImage);
            Assert.IsFalse(HasFilter(view), "HTML: na casa o brilho não mexe no texto");

            yield return Tap(_keyboard.upArrowKey);
            yield return Tap(_keyboard.upArrowKey);
            Assert.AreEqual("Modo de baixo consumo", view.Page.HelpName);
            var (rate, vSync) = (Application.targetFrameRate, QualitySettings.vSyncCount);
            yield return Tap(_keyboard.leftArrowKey);
            Assert.AreEqual(30, Application.targetFrameRate, "HTML: 30 quadros por segundo");
            Assert.AreEqual(0, QualitySettings.vSyncCount, "com vSync o limite não vale");
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual((rate, vSync), (Application.targetFrameRate, QualitySettings.vSyncCount), "volta ao que era");
        }

        [UnityTest]
        public IEnumerator Accessibility_ReadingAndCursor_ApplyAtOnce_ToScreensAndPapers()
        {
            yield return LoadScene();
            var s = _boot.State;
            var letter = Object.FindAnyObjectByType<Glasswright.UI.House.LetterPaperView>(FindObjectsInactive.Include);
            _boot.OpenPause();
            _boot.Pause.Press(PauseOptions);
            var view = _boot.OptionsScreen;
            yield return null;
            yield return null;
            var root = view.GetComponent<UIDocument>().rootVisualElement;
            Assert.IsFalse(root.ClassListContains(LegibilityDocuments.PrintClass));
            Assert.IsNull(_boot.ShownCursor);

            yield return Tap(_keyboard.eKey);
            yield return Tap(_keyboard.eKey);
            Assert.AreEqual("Tamanho do texto", view.Page.Rows[0].Name);
            CollectionAssert.AreEqual(new[] { "100%", "125%", "150%", "175%", "200%" }, view.Page.Rows[0].Values);
            var help = root.Q<Label>("op-ajuda-texto");
            var size = help.resolvedStyle.fontSize;
            yield return Tap(_keyboard.rightArrowKey);
            yield return null;
            Assert.AreEqual(size * 1.25f, help.resolvedStyle.fontSize, 0.06, "vale na hora");
            yield return Tap(_keyboard.rightArrowKey);
            yield return null;
            Assert.AreEqual(size * 1.5f, help.resolvedStyle.fontSize, 0.06, "sai a folha anterior");

            yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual("Letra de forma nas cartas", view.Page.Rows[1].Name);
            CollectionAssert.AreEqual(new[] { "Desligada", "Ligada" }, view.Page.Rows[1].Values);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual("ligada", s.Options[OptionsCatalog.PrintLettering]);
            Assert.IsTrue(root.ClassListContains(LegibilityDocuments.PrintClass), "vale na hora");
            Assert.IsTrue(letter == null || letter.GetComponentInChildren<UIDocument>(true).rootVisualElement?
                .ClassListContains(LegibilityDocuments.PrintClass) != false, "e nos papéis em textura");

            yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual("Espaço entre letras e linhas", view.Page.HelpName);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.IsTrue(root.ClassListContains(LegibilityDocuments.WideClass));
            Assert.IsFalse(root.ClassListContains(LegibilityDocuments.WideBenchClass), "na casa, só os textos longos");

            yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual("Fundo atrás do texto", view.Page.HelpName);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.IsTrue(root.ClassListContains(LegibilityDocuments.SolidClass));

            yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual("Interface em alto contraste", view.Page.HelpName);
            var panel = root.Q(className: "gw-op__painel");
            Assert.AreEqual(1, panel.resolvedStyle.borderLeftWidth, 0.01);
            yield return Tap(_keyboard.leftArrowKey);
            yield return null;
            Assert.IsTrue(root.ClassListContains(LegibilityDocuments.ContrastClass));
            Assert.AreEqual(3, panel.resolvedStyle.borderLeftWidth, 0.01, "HTML: bordas de 3 px");

            for (var i = 0; i < 4; i++) yield return Tap(_keyboard.downArrowKey);
            Assert.AreEqual("Tamanho do cursor", view.Page.HelpName);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(48, _boot.ShownCursor.width);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(72, _boot.ShownCursor.width);

            s.Options.Clear();
            yield return null;
            Assert.IsNull(_boot.ShownCursor);
            Assert.IsFalse(root.ClassListContains(LegibilityDocuments.PrintClass) || root.ClassListContains(LegibilityDocuments.WideClass) ||
                root.ClassListContains(LegibilityDocuments.SolidClass) || root.ClassListContains(LegibilityDocuments.ContrastClass), "de volta ao padrão");
            yield return null;
            Assert.AreEqual(size, help.resolvedStyle.fontSize, 0.01);
        }

        [UnityTest]
        public IEnumerator Legibility_Theme_ChangesTheHandwritingTheSpacingAndTheBackground()
        {
            yield return LoadScene();
            var root = Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Exclude)
                .Select(d => d.rootVisualElement).First(r => r?.Q("caption") != null);
            var caption = root.Q<Label>("caption-text");
            var box = root.Q("caption");
            var hand = new Label("Ada");
            hand.AddToClassList("gw-banner__recibo");
            foreach (var document in Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Exclude))
                if (document.rootVisualElement?.Q(className: "gw-banner") != null) document.rootVisualElement.Q(className: "gw-banner").Add(hand);
            Assert.IsNotNull(hand.panel, "sem o banner na cena");
            yield return null;
            StringAssert.StartsWith("Caveat", hand.resolvedStyle.unityFont.name);
            Assert.AreEqual(31, hand.resolvedStyle.fontSize, 0.01);

            _boot.State.Options[OptionsCatalog.PrintLettering] = "ligada";
            _boot.State.Options[OptionsCatalog.TextSpacing] = "amplo";
            _boot.State.Options[OptionsCatalog.TextBackground] = "opaco";
            yield return null;
            yield return null;
            StringAssert.StartsWith("DMSans", hand.resolvedStyle.unityFont.name);
            Assert.AreEqual(26, hand.resolvedStyle.fontSize, 0.01, "HTML: zoom 1 em vez de 1,18");
            Assert.AreEqual(0.9f, caption.resolvedStyle.letterSpacing, 0.01, "HTML: .03em");
            Assert.AreEqual(new Color32(0x24, 0x18, 0x0E, 0xFF), (Color32)box.resolvedStyle.borderTopColor);
            Assert.AreEqual(new Color32(0xF4, 0xE7, 0xCB, 0xFF), (Color32)box.resolvedStyle.backgroundColor);
        }

        private static bool HasFilter(Component view) =>
            view.GetComponent<UIDocument>().rootVisualElement.resolvedStyle.filter.Any();

        [UnityTest]
        public IEnumerator Bench_OptionsApplyOnTheWayBack_AndTheTableIgnoresTheKeys()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.GlassMode = GlassMode.Off;
            s.ActiveBoard = new GalleryBoard { StainedGlass = "V02", Cut = "classico", Size = 48, Scale = "real", Pieces = 48, Value = 100 };
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            _boot.House.Find(RoomIds.Workshop).Station("mesa").Activate();
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            _boot.Bench.Table.Pieces[0].Placed = true;
            var reference = _boot.Bench.Table.Reference.Pressed;

            yield return Tap(_keyboard.escapeKey);
            _boot.Pause.Press(PauseOptions);
            yield return null;
            yield return null;
            yield return Tap(_keyboard.eKey);
            yield return Tap(_keyboard.qKey);
            yield return Tap(_keyboard.eKey);
            Assert.AreEqual(1, _boot.OptionsScreen.Page.Tab);
            Assert.AreEqual(reference, _boot.Bench.Table.Reference.Pressed, "Q não chega à mesa");
            for (var i = 0; i < 3; i++) yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual("exato", s.Options["mesa.encaixe"]);
            var rig = Object.FindAnyObjectByType<Glasswright.Bench.Table.TableCameraRig>();
            Assert.IsFalse(rig.ReducedMotion);
            s.Options[OptionsCatalog.ReducedMotion] = "ligado";
            s.Options[OptionsCatalog.Brightness] = "120";
            s.Options[OptionsCatalog.HighContrast] = "ligado";
            s.Options[OptionsCatalog.LowPower] = "ligado";

            var before = _boot.Bench.Table;
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(_boot.BenchOpen);
            Assert.AreNotSame(before, _boot.Bench.Table, "a mesa reabre com as opções novas");
            Assert.IsTrue(_boot.Bench.Table.Pieces[0].Placed, "no mesmo ponto");
            Assert.IsTrue(rig.ReducedMotion, "a câmera vai direto");
            var surface = Object.FindAnyObjectByType<Glasswright.Bench.Table.TableSurface>();
            Assert.IsTrue(surface.HighContrast, "e as peças ganham o contorno");
            Assert.IsTrue(surface.LowPower && surface.SolderLayer.LowPower && rig.LowPower, "e o brilho cai");
            Assert.LessOrEqual(rig.PixelRatio, 1);
            Assert.IsFalse(rig.Model.Tilted, "HTML: GWTILT, sem o tampo inclinado");
            Assert.AreEqual(1.2f, Shader.GetGlobalFloat("_GwPanelBrightness"), 1e-6, "HTML: na bancada o brilho cobre o palco");
            yield return null;
            yield return null;
            Assert.IsFalse(_boot.Pause.Shown, "HTML: L.fechar volta à mesa");
            // O cartão de ferramenta nova (E08) pode abrir junto com a mesa e segura o input até fechar.
            var input = Object.FindAnyObjectByType<Glasswright.Bench.Table.TablePieceInput>();
            for (var i = 0; i < 300 && !input.isActiveAndEnabled; i++) yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(input.isActiveAndEnabled);
            Assert.IsFalse(input.Suspended);
            yield return Tap(_keyboard.qKey);
            Assert.AreNotEqual(reference, _boot.Bench.Table.Reference.Pressed, "a mesa volta a ouvir");
        }

        [UnityTest]
        public IEnumerator Bench_SlowFrames_SuggestLowPower_AndTheButtonTurnsItOn()
        {
            yield return LoadScene();
            var s = _boot.State;
            s.Sheets.Clear();
            s.GlassMode = GlassMode.Off;
            s.ActiveBoard = new GalleryBoard { StainedGlass = "V02", Cut = "classico", Size = 48, Scale = "real", Pieces = 48, Value = 100 };
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            _boot.House.Find(RoomIds.Workshop).Station("mesa").Activate();
            for (var i = 0; i < 300 && !_boot.BenchOpen; i++) yield return null;
            var notices = Object.FindAnyObjectByType<Glasswright.UI.Bench.BenchNoticesView>();
            for (var i = 0; i < 300 && notices.Text("bench.aviso.lento") == null; i++) yield return null;

            for (var i = 0; i < 190; i++) _boot.WatchFrameRate(.1f);
            CollectionAssert.AreEqual(new[]
            {
                "O jogo está abaixo de 40 quadros por segundo. O modo de baixo consumo deixa tudo mais leve."
            }, notices.ShownTexts, "HTML: avisos.quedaQuadros, uma vez");
            Assert.IsTrue(s.LowPowerSuggested);
            yield return null;
            yield return null;

            var button = notices.GetComponent<UIDocument>().rootVisualElement.Q<Button>(className: "aviso__btn");
            Assert.AreEqual("Ligar", button.text);
            var at = button.worldBound.center / button.panel.visualTree.layout.size;
            var input = Object.FindAnyObjectByType<Glasswright.Bench.Table.TablePieceInput>();
            var rig = Object.FindAnyObjectByType<Glasswright.Bench.Table.TableCameraRig>();
            var pixel = new Vector2(at.x * Screen.width, (1 - at.y) * Screen.height);
            Assert.IsTrue(input.OverInterface(rig.Viewport.ToLogical(new Unity.Mathematics.double2(pixel.x, pixel.y))), "o aperto fica com o aviso, não com a mesa");
            using (var e = NavigationSubmitEvent.GetPooled())
            {
                e.target = button;
                button.SendEvent(e);
            }
            yield return null;
            Assert.AreEqual("ligado", s.Options[OptionsCatalog.LowPower]);
            Assert.IsTrue(_boot.LowPower);
            var surface = Object.FindAnyObjectByType<Glasswright.Bench.Table.TableSurface>();
            Assert.IsTrue(surface.LowPower && surface.SolderLayer.LowPower && rig.LowPower, "na mesa aberta, sem reabrir");
            CollectionAssert.AreEqual(new[] { "Modo de baixo consumo ligado. Desliga nas Opções." }, notices.ShownTexts);
        }
    }
}
