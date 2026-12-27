using System;
using Glasswright.Framework.Input;
using Glasswright.Framework.Picking;
using Glasswright.Framework.Reading;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

namespace Glasswright.UI.Hud
{
    /// <summary>
    /// Fala/legenda aberta no avanço de leitura (A05), com a dica "… para continuar", e o verbo do hotspot com o foco.
    /// Só mostra: quem abre e fecha o texto é o <see cref="ReadingAdvance"/>. Textos pela Localization (tabela UI).
    /// </summary>
    public sealed class CaptionView : MonoBehaviour
    {
        [SerializeField] private UIDocument _document;

        [Header("Dicas (HTML: GWDLG)")]
        [SerializeField] private LocalizedString _hintClick;
        [SerializeField] private LocalizedString _hintEnter;
        [SerializeField] private LocalizedString _hintButtonA;
        [SerializeField] private LocalizedString _hintTap;
        [SerializeField] private LocalizedString _hintClose;
        [SerializeField] private LocalizedString _hintCaption;

        private const string HintSymbol = " ▾";

        private readonly string[] _hints = new string[Enum.GetValues(typeof(ReadingHint)).Length];
        private ReadingAdvance _reading;
        private SceneInputDriver _input;
        private VisualElement _box;
        private Label _text;
        private Label _hint;
        private Label _verb;
        private Label _screenHint;
        private Label _seal;
        private double _sealUntil;
        private ReadingText _shown;
        private LocalizedString _shownBody;
        private LocalizedString _shownVerb;

        /// <summary>Texto que está na tela agora (para os testes).</summary>
        internal string CurrentText => _text?.text;

        internal string CurrentHint => _hint != null && _hint.style.display != DisplayStyle.None ? _hint.text : null;

        internal string CurrentVerb => _verb?.text;

        /// <summary>O rótulo do foco está apagado (para os testes).</summary>
        internal bool VerbDimmed => _verb != null && _verb.ClassListContains(DimClass);

        private const string DimClass = "gw-verb--dim";

        /// <summary>Apaga o rótulo do foco: a estação só responde com legenda (HTML: #label.gwDim, GWbloqMesa).</summary>
        /// <summary>Mostra ou esconde todo o HUD deste documento (HTML: body.gwBenchVeu e a bancada por cima).</summary>
        public void SetVisible(bool on)
        {
            var root = _document != null ? _document.rootVisualElement : null;
            if (root != null) root.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            Visible = on;
        }

        /// <summary>O HUD deste documento está à vista.</summary>
        public bool Visible { get; private set; } = true;

        public void SetVerbDimmed(bool dimmed) => _verb?.EnableInClassList(DimClass, dimmed);

        /// <summary>A dica no alto da tela que está à vista, ou null (para os testes).</summary>
        internal string CurrentScreenHint =>
            _screenHint != null && _screenHint.style.display != DisplayStyle.None ? _screenHint.text : null;

        /// <summary>A dica no alto da tela; vazia some. HTML: Oe.hint (#hint).</summary>
        public void ShowScreenHint(string text)
        {
            if (_screenHint == null) return;
            _screenHint.text = text ?? "";
            _screenHint.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>O selo carimbado na tela que está à vista, ou null (para os testes).</summary>
        internal string CurrentSeal => _seal != null && _seal.style.display != DisplayStyle.None ? _seal.text : null;

        /// <summary>
        /// Carimba um elogio curto à direita, no alto, por alguns segundos; é só enfeite (HTML: GWJUICE.seloTela).
        /// </summary>
        public void ShowSeal(string text, float seconds)
        {
            if (_seal == null) return;
            // HTML: .gwSelo, text-transform uppercase, na língua do jogo.
            var locale = LocalizationSettings.SelectedLocale;
            _seal.text = locale != null ? text.ToUpper(locale.Identifier.CultureInfo) : text.ToUpperInvariant();
            _seal.style.display = DisplayStyle.Flex;
            _sealUntil = Time.realtimeSinceStartupAsDouble + seconds;
        }

        public void HideSeal()
        {
            if (_seal != null) _seal.style.display = DisplayStyle.None;
        }

        public void Init(ReadingAdvance reading, SceneInputDriver input)
        {
            _reading = reading ?? throw new ArgumentNullException(nameof(reading));
            _input = input;
            if (_input != null) _input.FocusChanged += OnFocusChanged;
        }

        private void OnEnable()
        {
            var root = _document.rootVisualElement;
            _box = root.Q("caption");
            _text = root.Q<Label>("caption-text");
            _hint = root.Q<Label>("caption-hint");
            _verb = root.Q<Label>("verb");
            _screenHint = root.Q<Label>("screen-hint");
            ShowScreenHint("");
            _seal = root.Q<Label>("seal");
            HideSeal();
            Watch(_hintClick, ReadingHint.Click);
            Watch(_hintEnter, ReadingHint.Enter);
            Watch(_hintButtonA, ReadingHint.ButtonA);
            Watch(_hintTap, ReadingHint.Tap);
            Watch(_hintClose, ReadingHint.Close);
            Watch(_hintCaption, ReadingHint.Caption);
            OnVerb("");
            Show(null);
        }

        private void OnDisable()
        {
            SetBody(null);
            SetVerb(null);
            if (_input != null) _input.FocusChanged -= OnFocusChanged;
            if (_focused != null) _focused.VerbChanged -= OnFocusedVerb;
            _focused = null;
        }

        private void Watch(LocalizedString s, ReadingHint hint)
        {
            if (s == null || s.IsEmpty) return;
            s.StringChanged += value => _hints[(int)hint] = value;
        }

        private void Update()
        {
            if (CurrentSeal != null && Time.realtimeSinceStartupAsDouble >= _sealUntil) HideSeal();
            if (_reading == null) return;
            if (_reading.Active != _shown) Show(_reading.Active);
            if (_shown == null || _shown.InBalloon) return;
            _hint.text = (HintText ?? "") + HintSymbol;
            _hint.style.display = _reading.HintVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>A dica do texto aberto, pelo último dispositivo; o balão do personagem usa a mesma.</summary>
        public string HintText => _reading != null ? _hints[(int)_reading.Hint] : null;

        private void Show(ReadingText text)
        {
            _shown = text;
            if (text != null && text.InBalloon) text = null; // o balão do personagem mostra a fala
            SetBody(text?.Body);
            if (text == null) _text.text = "";
            _box.style.display = text == null ? DisplayStyle.None : DisplayStyle.Flex;
            _box.EnableInClassList("gw-caption--modal", text != null && text.Modal);
            // Legenda não modal deixa o clique atravessar até a cena (A05).
            _box.pickingMode = text != null && text.Modal ? PickingMode.Position : PickingMode.Ignore;
            _hint.style.display = DisplayStyle.None;
        }

        private Hotspot _focused;

        private void SetBody(LocalizedString body)
        {
            if (_shownBody != null) _shownBody.StringChanged -= OnBody;
            _shownBody = body;
            if (body != null && !body.IsEmpty) body.StringChanged += OnBody;
        }

        private void OnBody(string value) => _text.text = value;

        private void OnFocusChanged(Hotspot h)
        {
            if (_focused != null) _focused.VerbChanged -= OnFocusedVerb;
            _focused = h;
            if (h != null) h.VerbChanged += OnFocusedVerb;
            SetVerb(h != null ? h.Verb : null);
        }

        // O verbo da estação em foco mudou com o estado (HTML: GWverboCasa, lido a cada quadro).
        private void OnFocusedVerb(Hotspot h) => SetVerb(h.Verb);

        private void SetVerb(LocalizedString verb)
        {
            if (_shownVerb != null) _shownVerb.StringChanged -= OnVerb;
            _shownVerb = verb;
            if (verb != null && !verb.IsEmpty) verb.StringChanged += OnVerb;
            else if (_verb != null) OnVerb("");
        }

        private void OnVerb(string value)
        {
            _verb.text = value;
            _verb.style.display = string.IsNullOrEmpty(value) ? DisplayStyle.None : DisplayStyle.Flex;
        }
    }
}
