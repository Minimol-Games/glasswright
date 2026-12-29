using System;
using System.Collections.Generic;
using Glasswright.Core.Options;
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

        [Header("Etiqueta do foco (HTML: #label)")]
        [Tooltip("A tecla do A no teclado e no controle.")]
        [SerializeField] private HudKeyGlyph _keyA;

        private const string HintSymbol = " ▾";

        private readonly string[] _hints = new string[Enum.GetValues(typeof(ReadingHint)).Length];
        private ReadingAdvance _reading;
        private SceneInputDriver _input;
        private VisualElement _box;
        private Label _text;
        private Label _hint;
        private VisualElement _verb;
        private Label _verbDoor;
        private Label _verbText;
        private Label _verbKey;
        private bool _stationLabel;
        private bool _keyShown = true;
        private Bounds _stationBounds;
        private bool _hasStationBounds;
        private (bool Pad, PadFamily Family, Locale Locale)? _keyLook;
        private Label _screenHint;
        private Label _seal;
        private double _sealUntil;
        private ReadingText _shown;
        private LocalizedString _shownBody;
        private LocalizedString _shownVerb;

        /// <summary>Texto que está na tela agora (para os testes).</summary>
        internal string CurrentText => _text?.text;

        internal string CurrentHint => _hint != null && _hint.style.display != DisplayStyle.None ? _hint.text : null;

        internal string CurrentVerb => _verbText?.text;

        /// <summary>A etiqueta inteira, na ordem em que se lê ("Enter Abrir a carta"), ou null escondida (para os testes).</summary>
        internal string CurrentLabel
        {
            get
            {
                if (_verb == null || _verb.style.display == DisplayStyle.None) return null;
                var parts = new List<string>();
                foreach (var child in _verb.Children())
                    if (child is Label l && l.style.display != DisplayStyle.None) parts.Add(l.text);
                return string.Join(" ", parts);
            }
        }

        /// <summary>O ponto da etiqueta na tela, em frações da largura e da altura a partir do alto (para os testes).</summary>
        internal Vector2 LabelPoint { get; private set; }

        /// <summary>O rótulo do foco está apagado (para os testes).</summary>
        internal bool VerbDimmed => _verb != null && _verb.ClassListContains(DimClass);

        private const string DimClass = "gw-verb--dim";

        /// <summary>Mostra ou esconde todo o HUD deste documento (HTML: body.gwBenchVeu e a bancada por cima).</summary>
        public void SetVisible(bool on)
        {
            var root = _document != null ? _document.rootVisualElement : null;
            if (root != null) root.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            Visible = on;
        }

        /// <summary>O HUD deste documento está à vista.</summary>
        public bool Visible { get; private set; } = true;

        /// <summary>Apaga o rótulo do foco: a estação só responde com legenda (HTML: #label.gwDim, GWbloqMesa).</summary>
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
            _verb = root.Q("verb");
            _verbDoor = root.Q<Label>("verb-door");
            _verbText = root.Q<Label>("verb-text");
            _verbKey = root.Q<Label>("verb-key");
            _keyLook = null;
            ClearStationLabel();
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
            ClearStationLabel();
            SetVerb(h != null ? h.Verb : null);
        }

        /// <summary>
        /// A etiqueta da estação do cômodo: o nome, com o "Porta" na frente nas passagens e a tecla depois. O verbo fica na
        /// pílula do canto. Vale até o foco mudar. HTML: sv, li (o #label do hub).
        /// </summary>
        public void ShowStationLabel(string text, string door, bool key)
        {
            if (_verb == null || _focused == null) return;
            if (!_stationLabel) _hasStationBounds = _focused.TryGetVisibleBounds(out _stationBounds);
            _stationLabel = true;
            _verbText.text = text;
            _verbDoor.text = door ?? "";
            _verbDoor.style.display = string.IsNullOrEmpty(door) ? DisplayStyle.None : DisplayStyle.Flex;
            _verbKey.BringToFront();
            _keyShown = key;
            _verb.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
            SyncKey();
        }

        // Nas telas: a tecla e o verbo (HTML: S_).
        private void ClearStationLabel()
        {
            _stationLabel = false;
            _hasStationBounds = false;
            _keyShown = true;
            if (_verbDoor != null) _verbDoor.style.display = DisplayStyle.None;
            _verbKey?.SendToBack();
        }

        private void SyncKey()
        {
            var look = (_reading != null && _reading.LastVia == InputVia.Gamepad, PadButtons.Family, LocalizationSettings.SelectedLocale);
            if (!look.Equals(_keyLook))
            {
                _keyLook = look;
                HudKeyLabel.Set(_verbKey, "A", _keyA.Text(look.Item1), look.Item1);
            }
            _verbKey.style.display = _keyShown ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void LateUpdate()
        {
            if (_verb == null || _focused == null || _verb.style.display == DisplayStyle.None) return;
            SyncKey();
            PlaceLabel();
        }

        // HTML: Z_, com o #label do hub (o topo da caixa medida no foco, entre 9% e 96%) e o das telas (S_, entre 15% e 94%).
        private void PlaceLabel()
        {
            var parent = _verb.parent;
            var size = parent.layout.size;
            if (!(size.x > 0) || !(size.y > 0)) return;
            var at = LabelTarget(_input != null ? _input.Camera : null);
            var half = _verb.layout.width / 2;
            var margin = SideMargin + (float.IsNaN(half) ? 0 : half);
            var x = size.x > 2 * margin ? Mathf.Clamp(at.x * size.x, margin, size.x - margin) : size.x / 2;
            LabelPoint = new Vector2(x / size.x, at.y);
            _verb.style.left = x;
            _verb.style.top = at.y * size.y;
        }

        private const float SideMargin = 24;

        private Vector2 LabelTarget(Camera camera)
        {
            var foot = new Vector2(.5f, .99f);
            if (camera == null || _focused.LabelPlacement == LabelPlacement.ScreenFoot) return foot;
            if (_focused.LabelPlacement == LabelPlacement.AtTheAnchor)
            {
                var a = camera.WorldToViewportPoint(_focused.AnchorPosition);
                return new Vector2(a.x, 1 - a.y) + _focused.LabelShift / 100;
            }
            if (_stationLabel)
            {
                if (!_hasStationBounds) return foot;
                var c = _stationBounds.center;
                var top = camera.WorldToViewportPoint(new Vector3(c.x, _stationBounds.max.y, c.z));
                return new Vector2(top.x, Mathf.Clamp(1 - top.y, .09f, .96f));
            }
            if (!_focused.TryGetVisibleBounds(out var b)) return foot;
            float left = float.MaxValue, right = float.MinValue, high = float.MinValue;
            for (var i = 0; i < 8; i++)
            {
                var p = camera.WorldToViewportPoint(new Vector3((i & 1) != 0 ? b.max.x : b.min.x,
                    (i & 2) != 0 ? b.max.y : b.min.y, (i & 4) != 0 ? b.max.z : b.min.z));
                left = Mathf.Min(left, p.x);
                right = Mathf.Max(right, p.x);
                high = Mathf.Max(high, p.y);
            }
            return new Vector2((left + right) / 2, Mathf.Clamp(1 - high, .15f, .94f));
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
            if (_stationLabel) return;
            _verbText.text = value;
            _verb.style.display = string.IsNullOrEmpty(value) ? DisplayStyle.None : DisplayStyle.Flex;
        }
    }
}
