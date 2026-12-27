using System;
using System.Globalization;
using Glasswright.Core.Bench.Tools;
using Glasswright.Core.Options;
using Glasswright.Framework.Bench;
using Glasswright.Framework.Input;
using Glasswright.UI.Paper;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// E08 · o cartão de ferramenta nova por cima da mesa (HTML: GWL8 SCR.cartao): véu, o papel de 1040 px no palco de
    /// 1600 × 900, o carimbo "Ferramenta nova", a moldura de "Como funciona", de onde vem, o nome, "Para que serve",
    /// "Como se usa" com as teclas, o bilhete da Ada, a nota da prateleira e o "Entendi". Os textos vêm da tabela UI
    /// (bench.card.*). O "Entendi" vem do botão, do Enter, do Espaço, do Esc e do A ou B do gamepad
    /// (HTML: act e key); quem decide se já vale é a bancada.
    /// </summary>
    public sealed class ToolCardView : MonoBehaviour, IToolCardScreen, ISuspendable, IKeyLabels
    {
        private const string HiddenClass = "gw-cartao-escondido";
        private const string WaitClass = "cartao__ok--espera";
        private const string LessonClass = "gw-cartao-licao";

        [SerializeField] private UIDocument _document;

        [Tooltip("A tabela dos textos (UI): bench.card.*.")]
        [SerializeField] private LocalizedStringTable _texts;

        [Tooltip("A figura de \"Como funciona\" de cada demonstração; as legendas são bench.demo.<demo>, separadas por \"|\", e as de cada passo, " +
                 "bench.demo.<demo>.steps.")]
        [SerializeField] private ToolDemoPicture[] _pictures = new ToolDemoPicture[0];

        private VisualElement _root;
        private VisualElement _stage;
        private Button _ok;
        private StringTable _table;
        private ToolCard _card;
        private bool _lesson;
        private ToolDemoFrame _demo;
        private bool _reducedMotion;

        /// <inheritdoc />
        public event Action Confirmed;

        /// <summary>O cartão está à vista (para os testes).</summary>
        internal bool Shown => _card != null && _root != null && !_root.ClassListContains(HiddenClass);

        /// <summary>O "Entendi" já tem cor cheia (para os testes).</summary>
        internal bool Ready => _ok != null && !_ok.ClassListContains(WaitClass);

        /// <summary>A demonstração (para os testes).</summary>
        internal ToolDemoFrame Demo => _demo;

        /// <inheritdoc />
        public bool ReducedMotion
        {
            set
            {
                if (value == _reducedMotion) return;
                _reducedMotion = value;
                Refresh();
            }
        }

        /// <summary>O texto de um elemento do cartão (para os testes); null escondido.</summary>
        internal string TextOf(string name)
        {
            var e = _root?.Q(name);
            for (var a = e; a != null; a = a.parent)
                if (a.ClassListContains(HiddenClass)) return null;
            return e is TextElement t ? t.text : null;
        }

        /// <inheritdoc />
        public void Show(ToolCard card)
        {
            if (card == _card) return;
            Open(card, false);
        }

        /// <summary>E05 · mostra o cartão já visto, aberto da prateleira: fundo fechado, "Lição da bancada" e "Voltar" (HTML: rever).</summary>
        public void ShowLesson(ToolCard card) => Open(card, true);

        private void Open(ToolCard card, bool lesson)
        {
            _card = card;
            _lesson = lesson;
            SetReady(false);
            _demo?.Restart();
            Refresh();
        }

        /// <inheritdoc />
        public void SetReady(bool ready) => _ok?.EnableInClassList(WaitClass, !ready);

        private void OnEnable()
        {
            _root = _document != null ? _document.rootVisualElement?.Q("card-root") : null;
            if (_root == null) return;
            _stage = _root.Q("card-stage");
            _ok = _root.Q<Button>("card-ok");
            _demo = new ToolDemoFrame(_root.Q("card-demo"));
            _demo.Restart();
            _ok.clicked += OnOk;
            _root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            _texts.TableChanged += OnTable;
            Refresh();
        }

        private void OnDisable()
        {
            if (_ok != null) _ok.clicked -= OnOk;
            _texts.TableChanged -= OnTable;
        }

        private void OnTable(StringTable table)
        {
            _table = table;
            Refresh();
        }

        // HTML: SCR.cartao.key, Enter, Espaço e Esc; o A e o B do gamepad fazem o mesmo.
        /// <summary>A pausa ou as Opções estão por cima (A04).</summary>
        public bool Suspended { get; set; }

        private void Update()
        {
            if (!Shown || Suspended) return;
            var k = Keyboard.current;
            var pad = Gamepad.current;
            var pressed = k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame ||
                                        k.spaceKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)
                          || pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame);
            if (pressed) Confirmed?.Invoke();
        }

        private void OnOk() => Confirmed?.Invoke();

        private ShortcutLabels _keys;

        /// <inheritdoc />
        public void SetKeyLabels(ShortcutLabels labels)
        {
            _keys = labels;
            Refresh();
        }

        private string Relabel(string key) => _keys != null ? _keys.Relabel(key) : key;

        private void Refresh()
        {
            if (_root == null) return;
            _root.EnableInClassList(HiddenClass, _card == null);
            _root.EnableInClassList(LessonClass, _lesson);
            if (_card == null)
            {
                _demo.Stop();
                return;
            }
            var id = _card.Id;
            Set("card-stamp", Upper(Text(_lesson ? "bench.card.lesson.stamp" : "bench.card.stamp")));
            _demo.ReducedMotion = _reducedMotion;
            var steps = "bench.demo." + _card.Demo + ".steps";
            _demo.Show(_card.Demo, PictureOf(_card.Demo), ToolDemoFrame.Captions(Text("bench.demo." + _card.Demo)),
                ToolDemoFrame.Captions(_table?.GetEntry(steps)?.GetLocalizedString()));
            Set("card-demo-label", Upper(Text("bench.card.demo")));
            Set("card-from", Upper(Text(_card.Store ? "bench.card.from.store" : "bench.card.from.kit")));
            Set("card-name", Text($"bench.card.{id}.name"));
            Set("card-for", Upper(Text("bench.card.for")));
            Set("card-does", Text($"bench.card.{id}.does"));
            Set("card-use", Upper(Text("bench.card.use")));
            // HTML: "Tecla " + KEY(tecla) + (tecla2 ? " e " + KEY(tecla2) : "") + " " + como + ".".
            var key = _card.Key != null;
            Set("card-key-word", key ? Text("bench.card.key").TrimEnd() : null);
            Set("card-key", Relabel(_card.Key));
            Set("card-and", _card.Key2 != null ? Text("bench.card.and").Trim() : null);
            Set("card-key2", Relabel(_card.Key2));
            Set("card-how", Text($"bench.card.{id}.how") + ".");
            Set("card-ada", $"“{Text($"bench.card.{id}.ada")}” — A.");
            Set("card-later", Text(_lesson ? "bench.card.lesson.later" : "bench.card.later"));
            Set("card-ok-key", "Enter");
            Set("card-ok-text", Text(_lesson ? "bench.card.lesson.ok" : "bench.card.ok"));
        }

        private Texture2D PictureOf(string demo)
        {
            foreach (var p in _pictures)
                if (p.Demo == demo) return p.Picture;
            return null;
        }

        private void Set(string name, string text)
        {
            var l = _root.Q<Label>(name);
            if (l == null) return;
            l.text = text ?? "";
            l.EnableInClassList(HiddenClass, text == null);
        }

        // HTML: text-transform: uppercase, que o USS não tem.
        private static string Upper(string s)
        {
            var locale = LocalizationSettings.SelectedLocale;
            var culture = locale != null ? locale.Identifier.CultureInfo : null;
            return s.ToUpper(culture ?? CultureInfo.InvariantCulture);
        }

        private string Text(string key)
        {
            var entry = _table?.GetEntry(key);
            return entry == null ? key : entry.GetLocalizedString();
        }

        // O palco de papel de 1600 × 900 no centro do painel, na maior escala que cabe (HTML: GWL8, E01).
        private void Fit()
        {
            var size = _root.layout.size;
            if (size.x <= 0 || size.y <= 0) return;
            var s = Mathf.Min(size.x / 1600f, size.y / 900f);
            _stage.style.scale = new Scale(new Vector3(s, s, 1));
            _stage.style.left = (size.x - 1600 * s) / 2;
            _stage.style.top = (size.y - 900 * s) / 2;
        }
    }
}
