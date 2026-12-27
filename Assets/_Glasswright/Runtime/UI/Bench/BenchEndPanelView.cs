using System;
using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Bench;
using Glasswright.Framework.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D11 · o painel do fim da mesa (HTML: ua, ds e .t06-fim): "Vitral montado", o vitral, o corte e as peças, o tempo
    /// com "sem ajuda" ou "com ajuda", a linha do recorde (com a estrela no recorde novo e no primeiro tempo), a do selo
    /// de latão e o "Voltar à mesa livre", que já vem com o foco (HTML: a2.querySelector(".btn.primario").focus()).
    /// Enter, Espaço e o A do gamepad apertam o botão. Os textos vêm da tabela UI (bench.end.*).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BenchEndPanelView : MonoBehaviour, IBenchEndPanel, ISuspendable
    {
        private const string HiddenClass = "gw-fim-escondido";
        private static readonly Color Gold = new Color32(0xF4, 0xD5, 0x8D, 0xFF); // HTML: --ouro-claro
        private static readonly Color Brass = new Color32(0xE6, 0xC3, 0x6A, 0xFF); // HTML: .t06-recorde.selo

        [SerializeField] private UIDocument _document;

        [Tooltip("A tabela dos textos (UI): bench.end.*, glass.name.* e bench.cut.name.*.")]
        [SerializeField] private LocalizedStringTable _texts;

        private VisualElement _root, _stage, _recordRow, _recordIcon, _sealRow, _sealIcon;
        private Button _back;
        private StringTable _table;
        private TableEndSummary _summary;

        /// <inheritdoc />
        public event Action Back;

        /// <summary>O painel está à vista (para os testes).</summary>
        public bool Shown => _summary != null && _root != null && !_root.ClassListContains(HiddenClass);

        /// <summary>O texto de um elemento (para os testes); null escondido ou vazio.</summary>
        public string TextOf(string name)
        {
            var e = _root?.Q(name);
            for (var a = e; a != null; a = a.parent)
                if (a.resolvedStyle.display == DisplayStyle.None || a.ClassListContains(HiddenClass)) return null;
            return e is TextElement t && !string.IsNullOrEmpty(t.text) ? t.text : null;
        }

        /// <summary>O texto da chave na língua atual, ou null enquanto a tabela não carregou.</summary>
        public string Text(string key, params object[] args) => _table?.GetEntry(key)?.GetLocalizedString(args);

        private void OnEnable()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            _root = _document.rootVisualElement?.Q("fim-root");
            if (_root == null) return;
            _stage = _root.Q("fim-stage");
            _recordRow = _root.Q("fim-record-row");
            _recordIcon = _root.Q("fim-record-icon");
            _sealRow = _root.Q("fim-seal-row");
            _sealIcon = _root.Q("fim-seal-icon");
            _back = _root.Q<Button>("fim-back");
            _back.clicked += OnBack;
            _recordIcon.generateVisualContent += ctx => BenchIcons.Draw(ctx, "estrela", 22, Gold);
            _sealIcon.generateVisualContent += ctx => BenchIcons.Draw(ctx, "selo", 22, Brass);
            _root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            if (_texts != null && !_texts.IsEmpty) _texts.TableChanged += OnTable;
            Refresh();
        }

        private void OnDisable()
        {
            if (_back != null) _back.clicked -= OnBack;
            if (_texts != null && !_texts.IsEmpty) _texts.TableChanged -= OnTable;
        }

        private void OnTable(StringTable table)
        {
            _table = table;
            Refresh();
        }

        /// <inheritdoc />
        public void Show(TableEndSummary summary)
        {
            if (_root == null) OnEnable();
            _summary = summary;
            Refresh();
            if (summary != null) _back?.Focus();
        }

        // HTML: o botão primário com o foco: Enter e Espaço o apertam; o A do gamepad faz o mesmo.
        /// <summary>A pausa ou as Opções estão por cima (A04).</summary>
        public bool Suspended { get; set; }

        private void Update()
        {
            if (!Shown || Suspended) return;
            var k = Keyboard.current;
            var pad = Gamepad.current;
            if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame ||
                              k.spaceKey.wasPressedThisFrame) ||
                pad != null && pad.buttonSouth.wasPressedThisFrame)
                OnBack();
        }

        private void OnBack()
        {
            if (Shown) Back?.Invoke();
        }

        private void Refresh()
        {
            if (_root == null) return;
            _root.EnableInClassList(HiddenClass, _summary == null);
            if (_summary == null) return;
            var s = _summary;
            Set("fim-title", Text("bench.end.title"));
            // HTML: `${F} · ${p.ficha.cortes[r]} · ${p.geral.pecas(v.pecas.length)}`.
            var name = Text("glass.name." + s.GlassId) ?? s.GlassId;
            var cut = Text("bench.cut.name." + s.Cut) ?? s.Cut;
            var pieces = Text(s.Pieces == 1 ? "bench.end.piece" : "bench.end.pieces", s.Pieces);
            Set("fim-line", $"{name} · {cut} · {pieces}");
            Set("fim-time", Text("bench.end.time", TableTimer.Format(s.Seconds)));
            var help = _root.Q<Label>("fim-help");
            help.EnableInClassList("sem-ajuda--com", !s.NoHelp);
            Set("fim-help", Text(s.NoHelp ? "bench.end.noHelp" : "bench.end.withHelp"));
            string record;
            switch (s.Line)
            {
                case RecordLine.NewRecord:
                    record = Text("bench.end.newRecord", TableTimer.Format(s.LineSeconds.Value));
                    break;
                case RecordLine.FirstTime:
                    record = Text("bench.end.firstTime");
                    break;
                default:
                    record = Text(s.LineNoHelp ? "bench.end.recordNoHelp" : "bench.end.record",
                        TableTimer.Format(s.LineSeconds.Value));
                    break;
            }
            Set("fim-record", record);
            var star = s.Line != RecordLine.Standing;
            _recordRow.EnableInClassList("t06-recorde--novo", star);
            _recordIcon.style.display = star ? DisplayStyle.Flex : DisplayStyle.None;
            _sealRow.style.display = s.Sealed ? DisplayStyle.Flex : DisplayStyle.None;
            Set("fim-seal", Text("bench.end.sealed"));
            _back.text = Text("bench.end.back") ?? "";
            _recordIcon.MarkDirtyRepaint();
            _sealIcon.MarkDirtyRepaint();
        }

        private void Set(string name, string text)
        {
            var l = _root.Q<Label>(name);
            if (l != null) l.text = text ?? "";
        }

        private void Fit()
        {
            var size = _root.layout.size;
            if (size.x <= 0 || size.y <= 0) return;
            var k = Mathf.Min(size.x / 1920f, size.y / 1080f);
            _stage.style.scale = new Scale(new Vector3(k, k, 1));
            _stage.style.left = (size.x - 1920 * k) / 2;
            _stage.style.top = (size.y - 1080 * k) / 2;
        }
    }
}
