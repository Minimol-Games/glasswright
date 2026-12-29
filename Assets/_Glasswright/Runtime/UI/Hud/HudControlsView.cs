using System;
using System.Collections.Generic;
using Glasswright.Framework.Input;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Hud
{
    /// <summary>
    /// As pílulas de controle no canto de baixo e o botão de voltar no alto da casa. HTML: If → Z0 (#pills) e #back, com
    /// os glifos do GWGLIF (.k; .gp no gamepad, .kl para LB/RB, .ka para o A).
    /// </summary>
    public sealed class HudControlsView : MonoBehaviour
    {
        [SerializeField] private UIDocument _document;

        [Tooltip("O glifo de cada tecla lógica (A, B, LB, RB) no teclado e no gamepad.")]
        [SerializeField] private HudKeyGlyph[] _glyphs = new HudKeyGlyph[0];

        private VisualElement _pills;
        private VisualElement _back;
        private VisualElement _backKey;
        private Label _backText;
        private Action _onBack;
        private readonly List<HudPill> _shown = new List<HudPill>();
        private readonly List<string> _texts = new List<string>();

        /// <summary>O texto de cada pílula à vista, com os glifos na frente ("Enter Chacoalhar"), para os testes.</summary>
        internal IReadOnlyList<string> PillTexts => _texts;

        /// <summary>As pílulas estão no canto da esquerda (para os testes).</summary>
        internal bool OnTheLeft => _pills != null && _pills.ClassListContains(LeftClass);

        private const string LeftClass = "gw-pills--left";

        /// <summary>O texto do botão de voltar ("Esc Loja"), ou null escondido.</summary>
        internal string BackText { get; private set; }

        /// <summary>Clica a pílula de índice <paramref name="i"/> (como o clique do HTML).</summary>
        internal void ClickPill(int i) => _shown[i].OnClick?.Invoke();

        internal void ClickBack() => _onBack?.Invoke();

        private void OnEnable()
        {
            var root = _document != null ? _document.rootVisualElement : null;
            if (root == null) return;
            _pills = root.Q<VisualElement>("pills");
            _back = root.Q<VisualElement>("back");
            _backKey = root.Q<VisualElement>("back-key");
            _backText = root.Q<Label>("back-text");
            var icon = root.Q<VisualElement>("back-icon");
            if (icon != null) icon.generateVisualContent += DrawBackIcon;
            _back?.RegisterCallback<ClickEvent>(_ => _onBack?.Invoke());
            Hide();
        }

        /// <summary>Esconde as pílulas e o botão (telas, cenas).</summary>
        public void Hide()
        {
            Show(Array.Empty<HudPill>(), false);
            ShowBack(null, false, null);
        }

        /// <summary>
        /// Troca as pílulas. <paramref name="pad"/> escolhe os glifos do gamepad; <paramref name="left"/> as põe no canto da
        /// esquerda, como nas telas 3D (HTML: #pills.left).
        /// </summary>
        public void Show(IReadOnlyList<HudPill> pills, bool pad, bool left = false)
        {
            _shown.Clear();
            _texts.Clear();
            if (_pills == null) return;
            _pills.Clear();
            _pills.EnableInClassList(LeftClass, left);
            foreach (var p in pills)
            {
                var pill = new VisualElement();
                pill.AddToClassList("gw-pill");
                var glyphs = new List<string>();
                foreach (var k in p.Keys) glyphs.Add(AddKey(pill, k, pad));
                var label = new Label(p.Text);
                label.AddToClassList("gw-pill__text");
                pill.Add(label);
                var click = p.Keys.Length == 1 ? p.OnClick : null;
                pill.EnableInClassList("gw-pill--click", click != null);
                if (click != null) pill.RegisterCallback<ClickEvent>(_ => click());
                _pills.Add(pill);
                _shown.Add(new HudPill(p.Keys, p.Text, click));
                _texts.Add(string.Join(" ", glyphs) + " " + p.Text);
            }
        }

        /// <summary>O botão de voltar com a tecla B; texto null esconde. HTML: #back (Et.back.on).</summary>
        public void ShowBack(string text, bool pad, Action onClick)
        {
            BackText = null;
            _onBack = text == null ? null : onClick;
            if (_back == null) return;
            _back.style.display = text == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (text == null) return;
            _backKey.Clear();
            var glyph = AddKey(_backKey, "B", pad);
            _backText.text = text;
            BackText = glyph + " " + text;
        }

        private string AddKey(VisualElement parent, string id, bool pad)
        {
            var text = Glyph(id, pad);
            var key = new Label();
            HudKeyLabel.Set(key, id, text, pad);
            parent.Add(key);
            return text;
        }

        private string Glyph(string id, bool pad)
        {
            foreach (var g in _glyphs)
            {
                if (g.Id != id) continue;
                return g.Text(pad);
            }
            return pad ? PadButtons.Name(id) : id;
        }

        /// <summary>A janela em arco com a cruz do HTML (svg 26×30 do #back).</summary>
        private static void DrawBackIcon(MeshGenerationContext ctx)
        {
            var r = ctx.visualElement.contentRect;
            var s = Mathf.Min(r.width / 26f, r.height / 30f);
            var o = new Vector2((r.width - 26f * s) / 2f, (r.height - 30f * s) / 2f);
            Vector2 P(float x, float y) => o + new Vector2(x * s, y * s);
            var p = ctx.painter2D;
            p.strokeColor = ctx.visualElement.resolvedStyle.color;
            p.lineWidth = 2.4f * s;
            p.BeginPath();
            p.MoveTo(P(3, 29));
            p.LineTo(P(3, 13));
            p.Arc(P(13, 13), 10f * s, 180f, 360f);
            p.LineTo(P(23, 29));
            p.ClosePath();
            p.Stroke();
            p.lineWidth = 1.6f * s;
            p.BeginPath();
            p.MoveTo(P(13, 3));
            p.LineTo(P(13, 29));
            p.MoveTo(P(3, 16));
            p.LineTo(P(23, 16));
            p.Stroke();
        }
    }
}
