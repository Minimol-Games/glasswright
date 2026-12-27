using System;
using System.Collections.Generic;
using Glasswright.Core.House;
using Glasswright.UI.Hud;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// B18, E13 · o fim da demo, em três páginas que tomam a tela: o último postal da Ada (HTML: GW94.postal), as seis janelas que
    /// acendem uma a uma (NV.cenaFinal) e o obrigado (a tela D01 da bancada). Quem abre cada uma, e o que vem depois, é de quem
    /// chama.
    /// </summary>
    public sealed class EndingView : MonoBehaviour
    {
        private const string HiddenClass = "gw-fim--oculto";
        private const string LitClass = "gw-fim__janela--acesa";
        private const float WindowWidth = 190;
        private const float WindowHeight = 250;
        private const float GlowReach = 60;
        private const int GlowRings = 12;
        private const int GlowSides = 48;

        private static readonly Color Blue = new Color32(63, 110, 224, 255);
        private static readonly Color BlueGlow = new Color32(74, 120, 255, 255);
        private static readonly Color Gold = new Color32(244, 213, 141, 255);

        [SerializeField] private UIDocument _document;

        [Tooltip("O glifo da tecla A.")]
        [SerializeField] private HudKeyGlyph[] _glyphs = new HudKeyGlyph[0];

        [Tooltip("Segundos até os botões aceitarem o toque (HTML: 0,9 s no postal).")]
        [SerializeField] private float _buttonDelay = 0.9f;

        private readonly List<VisualElement> _windows = new List<VisualElement>();

        private VisualElement _screen;
        private VisualElement _postcard;
        private VisualElement _finale;
        private VisualElement _thanks;
        private EndingTexts _texts;
        private Action _then;
        private Action _freeMode;
        private double _openedAt;
        private double _heldSince = -1;
        private int _choice;
        private bool _pad;

        public bool PostcardShown => Shown(_postcard);

        public bool FinaleShown => Shown(_finale);

        public bool ThanksShown => Shown(_thanks);

        /// <summary>Quantas janelas da cena estão acesas (testes).</summary>
        internal int LitWindows => _windows.FindAll(w => w.ClassListContains(LitClass)).Count;

        /// <summary>O texto de um rótulo pelo nome no UXML (testes).</summary>
        internal string TextOf(string name) => _screen.Q<Label>(name).text;

        private double Elapsed => Time.unscaledTimeAsDouble - _openedAt;

        private void OnEnable()
        {
            var root = _document != null ? _document.rootVisualElement : null;
            if (root == null) return;
            _screen = root.Q("fim-tela");
            _postcard = root.Q("fim-postal");
            _finale = root.Q("fim-cena");
            _thanks = root.Q("fim-obrigado");
            root.Q<Button>("fim-postal-guardar").clicked += Continue;
            root.Q<Button>("fim-livre").clicked += () => Choose(0);
            root.Q<Button>("fim-oficina").clicked += () => Choose(1);
            root.Q("fim-azul").generateVisualContent += DrawBlue;
            root.Q("fim-selo").generateVisualContent += DrawStamp;
            root.Q("fim-carimbo-aro").generateVisualContent += DrawPostmark;
            root.Q("fim-halo").generateVisualContent += ctx => Glow(ctx, ctx.visualElement.contentRect, Gold, 0.4f);
            _finale.RegisterCallback<ClickEvent>(_ => SkipByClick());
        }

        public void ShowPostcard(EndingTexts texts, bool pad, Action then)
        {
            Open(texts, pad, then);
            Set("fim-postal-cab", texts.PostcardHeader);
            Set("fim-postal-lugar", texts.PostcardPlace);
            Set("fim-postal-texto", texts.PostcardBody);
            Set("fim-postal-assina", texts.PostcardSignature);
            Set("fim-carimbo", texts.Postmark);
            Set("fim-postal-endereco", texts.PostcardAddress);
            Set("fim-postal-guardar-texto", texts.PostcardButton);
            Reveal(_postcard);
        }

        public void ShowFinale(EndingTexts texts, IReadOnlyList<EndingWindow> windows, bool pad, Action then)
        {
            Open(texts, pad, then);
            Set("fim-cena-cab", texts.FinaleHeading);
            Set("fim-cena-frase", texts.FinalePhrase);
            var row = _finale.Q("fim-janelas");
            row.Clear();
            _windows.Clear();
            foreach (var window in windows)
            {
                var item = NewWindow(window);
                _windows.Add(item);
                row.Add(item);
            }
            Reveal(_finale);
            RefreshFinale();
        }

        public void ShowThanks(EndingTexts texts, RenderTexture rose, bool pad, Action freeMode, Action workshop)
        {
            Open(texts, pad, workshop);
            _freeMode = freeMode;
            _choice = 0;
            Set("fim-obrigado-texto", texts.Thanks);
            Set("fim-completo-cab", texts.FullGameHeading);
            var list = _thanks.Q("fim-completo");
            list.Clear();
            foreach (var item in texts.FullGameItems.Split('\n'))
            {
                var label = new Label("\u2022  " + item) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("gw-fim__texto");
                label.AddToClassList("gw-fim__completo-item");
                list.Add(label);
            }
            _thanks.Q("fim-rosacea").style.backgroundImage = rose != null ? Background.FromRenderTexture(rose) : default;
            _screen.Q<Button>("fim-livre").text = texts.FreeModeButton;
            _screen.Q<Button>("fim-oficina").text = texts.WorkshopButton;
            Reveal(_thanks);
            RefreshChoice();
        }

        public void Close()
        {
            _then = _freeMode = null;
            Reveal(null);
        }

        /// <summary>Segue adiante: guarda o postal ou encerra a cena.</summary>
        internal void Continue()
        {
            if (PostcardShown && Elapsed < _buttonDelay) return;
            var then = _then;
            Close();
            then?.Invoke();
        }

        private void SkipByClick()
        {
            if (FinaleShown && Elapsed >= FinaleClock.AcceptAfter) Continue();
        }

        private void Choose(int choice)
        {
            if (!ThanksShown || Elapsed < _buttonDelay) return;
            var then = choice == 0 ? _freeMode : _then;
            Close();
            then?.Invoke();
        }

        private void Open(EndingTexts texts, bool pad, Action then)
        {
            if (_screen == null) OnEnable();
            _texts = texts;
            _pad = pad;
            _then = then;
            _freeMode = null;
            _heldSince = -1;
            _openedAt = Time.unscaledTimeAsDouble;
            RefreshKeys();
        }

        private void Reveal(VisualElement page)
        {
            _screen.EnableInClassList(HiddenClass, page == null);
            foreach (var p in new[] { _postcard, _finale, _thanks }) p.EnableInClassList(HiddenClass, p != page);
        }

        private bool Shown(VisualElement page) =>
            page != null && !_screen.ClassListContains(HiddenClass) && !page.ClassListContains(HiddenClass);

        private void Update()
        {
            if (_screen == null || _screen.ClassListContains(HiddenClass)) return;
            var k = Keyboard.current;
            var pad = Gamepad.current;
            var padPressed = pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.dpad.left.wasPressedThisFrame
                || pad.dpad.right.wasPressedThisFrame);
            if (padPressed || k != null && k.anyKey.wasPressedThisFrame)
            {
                _pad = padPressed;
                RefreshKeys();
            }
            var confirm = pad != null && pad.buttonSouth.wasPressedThisFrame || k != null && (k.enterKey.wasPressedThisFrame
                || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame);
            if (FinaleShown)
            {
                RunFinale(k, pad);
                return;
            }
            if (ThanksShown)
            {
                var left = k != null && k.leftArrowKey.wasPressedThisFrame || pad != null && pad.dpad.left.wasPressedThisFrame;
                var right = k != null && k.rightArrowKey.wasPressedThisFrame || pad != null && pad.dpad.right.wasPressedThisFrame;
                if (left || right)
                {
                    _choice = left ? 0 : 1;
                    RefreshChoice();
                }
                if (confirm) Choose(_choice);
                return;
            }
            if (confirm) Continue();
        }

        // Segurar A, Enter, Espaço, Esc ou o A do gamepad enche o botão e pula (HTML: kd e ku).
        private void RunFinale(Keyboard k, Gamepad pad)
        {
            RefreshFinale();
            var held = Elapsed >= FinaleClock.AcceptAfter && (pad != null && pad.buttonSouth.isPressed || k != null
                && (k.aKey.isPressed || k.enterKey.isPressed || k.spaceKey.isPressed || k.escapeKey.isPressed));
            if (!held) _heldSince = -1;
            else if (_heldSince < 0) _heldSince = Elapsed;
            var part = held ? (Elapsed - _heldSince) / FinaleClock.HoldToSkip : 0;
            _finale.Q("fim-pular-cheio").style.width = Length.Percent(Mathf.Clamp01((float)part) * 100);
            if (part >= 1 || FinaleClock.IsOver(Elapsed, _windows.Count)) Continue();
        }

        private void RefreshFinale()
        {
            var lit = FinaleClock.LitWindows(Elapsed, _windows.Count);
            for (var i = 0; i < _windows.Count; i++) _windows[i].EnableInClassList(LitClass, i < lit);
            _finale.Q("fim-azul").visible = FinaleClock.BlueIsLit(Elapsed, _windows.Count);
            _finale.Q("fim-cena-frase").visible = FinaleClock.PhraseIsShown(Elapsed, _windows.Count);
        }

        private void RefreshChoice()
        {
            _screen.Q("fim-livre").EnableInClassList("gw-fim__botao--foco", _choice == 0);
            _screen.Q("fim-oficina").EnableInClassList("gw-fim__botao--foco", _choice == 1);
        }

        private void RefreshKeys()
        {
            foreach (var g in _glyphs)
            {
                if (g.Id != "A") continue;
                var key = (_pad ? g.Pad : g.Keyboard).GetLocalizedString();
                Set("fim-postal-guardar-tecla", key);
                Set("fim-pular-texto", string.Format(_texts.FinaleSkip, key));
            }
        }

        private static VisualElement NewWindow(EndingWindow window)
        {
            var item = NewElement("gw-fim__janela");
            var space = NewElement("gw-fim__vao");
            var fit = Mathf.Min(WindowWidth / window.Size.x, WindowHeight / window.Size.y);
            var glow = NewElement("gw-fim__brilho");
            glow.style.width = window.Size.x * fit + GlowReach * 2;
            glow.style.height = window.Size.y * fit + GlowReach * 2;
            glow.generateVisualContent += ctx => Glow(ctx, ctx.visualElement.contentRect, window.Glow, 0.9f);
            var picture = NewElement("gw-fim__vitral");
            picture.style.width = window.Size.x * fit;
            picture.style.height = window.Size.y * fit;
            if (window.Picture != null) picture.style.backgroundImage = Background.FromRenderTexture(window.Picture);
            space.Add(glow);
            space.Add(picture);
            item.Add(space);
            item.Add(NewLabel(window.Title, "gw-fim__janela-titulo"));
            item.Add(NewLabel(window.Client, "gw-fim__janela-cliente"));
            return item;
        }

        private static VisualElement NewElement(string style)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList(style);
            return element;
        }

        private static Label NewLabel(string text, string style)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("gw-fim__texto");
            label.AddToClassList(style);
            return label;
        }

        private void Set(string name, string text) => _screen.Q<Label>(name).text = text ?? "";

        // Um brilho macio, que some do centro para a borda numa elipse: anéis de vértices com a cor cada vez mais fraca.
        private static void Glow(MeshGenerationContext ctx, Rect area, Color color, float alpha)
        {
            if (!RecordCatalogueArt.IsDrawable(area.size)) return;
            var mesh = ctx.Allocate((GlowRings + 1) * GlowSides, GlowRings * GlowSides * 6);
            for (var ring = 0; ring <= GlowRings; ring++)
            {
                var far = ring / (float)GlowRings;
                var fade = 1 - far * far * (3 - 2 * far);
                color.a = alpha * fade;
                for (var i = 0; i < GlowSides; i++)
                {
                    var angle = i * 2 * Mathf.PI / GlowSides;
                    var at = area.center + new Vector2(Mathf.Cos(angle) * area.width, Mathf.Sin(angle) * area.height) * (far / 2);
                    mesh.SetNextVertex(new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), tint = color });
                }
            }
            for (var ring = 0; ring < GlowRings; ring++)
            {
                for (var i = 0; i < GlowSides; i++)
                {
                    var a = ring * GlowSides + i;
                    var b = ring * GlowSides + (i + 1) % GlowSides;
                    foreach (var v in new[] { a, a + GlowSides, b + GlowSides, a, b + GlowSides, b }) mesh.SetNextIndex((ushort)v);
                }
            }
        }

        // HTML: .az.on, o losango azul da vitrine da oficina.
        private static void DrawBlue(MeshGenerationContext ctx)
        {
            var area = ctx.visualElement.contentRect;
            Glow(ctx, area, BlueGlow, 0.7f);
            var c = area.center;
            const float half = 15.5f;
            var p = ctx.painter2D;
            p.fillColor = Blue;
            p.BeginPath();
            p.MoveTo(c + new Vector2(0, -half));
            p.LineTo(c + new Vector2(half, 0));
            p.LineTo(c + new Vector2(0, half));
            p.LineTo(c + new Vector2(-half, 0));
            p.ClosePath();
            p.Fill();
        }

        // HTML: .selo i, os dois aros do selo azul.
        private static void DrawStamp(MeshGenerationContext ctx)
        {
            var c = ctx.visualElement.contentRect.center;
            var p = ctx.painter2D;
            Ring(p, c, 19, 5, new Color32(223, 232, 255, 64));
            Ring(p, c, 15, 2, new Color32(223, 232, 255, 255));
        }

        private static void DrawPostmark(MeshGenerationContext ctx)
        {
            var area = ctx.visualElement.contentRect;
            Ring(ctx.painter2D, area.center, Mathf.Min(area.width, area.height) / 2 - 1, 2, new Color32(60, 50, 40, 140));
        }

        private static void Ring(Painter2D p, Vector2 center, float radius, float width, Color color)
        {
            p.strokeColor = color;
            p.lineWidth = width;
            p.BeginPath();
            p.Arc(center, radius, 0, 360);
            p.Stroke();
        }
    }
}
