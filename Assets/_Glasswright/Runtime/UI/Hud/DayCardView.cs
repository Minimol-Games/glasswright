using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Glasswright.UI.Hud
{
    /// <summary>
    /// C18 · o cartão do dia: o papel sobre a madeira (<see cref="DayCardArt"/>), com a folha do calendário e o número do
    /// dia, a data longa e a linha do que a manhã trouxe; na chegada, o nome da cidade no lugar da folha. Fica até o toque (clique, Enter, Espaço, A), aceito depois de 350 ms; a dica de toque aparece em
    /// 1,5 s. Nada some por tempo (A05). HTML: NV.dayCard, #gwDay, .gwCal, .gwLinha, .gwTap.
    /// </summary>
    public sealed class DayCardView : MonoBehaviour
    {
        private const string HiddenClass = "gw-dia--oculto";
        private const string TapHiddenClass = "gw-dia__toque--oculto";

        /// <summary>HTML: tm1 = 350 ms antes de aceitar o toque.</summary>
        public const float AcceptDelay = 0.35f;

        /// <summary>HTML: tm3 = 1500 ms até a dica de toque.</summary>
        public const float TapHintDelay = 1.5f;

        [SerializeField] private UIDocument _document;

        private VisualElement _screen;
        private Label _number;
        private Label _date;
        private Label _line;
        private Label _title;
        private VisualElement _paper;
        private VisualElement _leaf;
        private VisualElement _tap;
        private Label _tapKey;
        private Label _tapText;
        private Action _onClose;
        private float _shownAt;

        public bool Shown => _screen != null && !_screen.ClassListContains(HiddenClass);

        /// <summary>O número na folha do calendário; null sem a folha.</summary>
        internal string NumberText => HasLeaf ? _number.text : null;

        /// <summary>O título no lugar da folha; null com ela.</summary>
        internal string TitleText => _title != null && !HasLeaf ? _title.text : null;

        internal string TapText => _tapKey?.text + " " + _tapText?.text;
        internal string DateText => _date?.text;
        internal string LineText => _line?.text;
        internal bool TapShown => _tap != null && !_tap.ClassListContains(TapHiddenClass);

        private bool HasLeaf => _leaf != null && _leaf.style.display != DisplayStyle.None;

        private void OnEnable()
        {
            var root = _document.rootVisualElement;
            _screen = root.Q("dia-tela");
            _number = root.Q<Label>("dia-numero");
            _date = root.Q<Label>("dia-data");
            _line = root.Q<Label>("dia-linha");
            _title = root.Q<Label>("dia-titulo");
            _paper = root.Q("dia-caixa");
            _leaf = root.Q("dia-folha");
            _tap = root.Q("dia-toque");
            _tapKey = root.Q<Label>("dia-toque-tecla");
            _tapText = root.Q<Label>("dia-toque-texto");
            if (_screen == null) return;
            _screen.RegisterCallback<PointerDownEvent>(OnPointerDown);
            _screen.generateVisualContent += DayCardArt.DrawWall;
            _paper.generateVisualContent += DrawPaper;
            _leaf.RegisterCallback<GeometryChangedEvent>(OnLeafMoved);
        }

        private void OnDisable()
        {
            if (_screen == null) return;
            _screen.UnregisterCallback<PointerDownEvent>(OnPointerDown);
            _screen.generateVisualContent -= DayCardArt.DrawWall;
            _paper.generateVisualContent -= DrawPaper;
            _leaf.UnregisterCallback<GeometryChangedEvent>(OnLeafMoved);
        }

        private void DrawPaper(MeshGenerationContext ctx) => DayCardArt.DrawPaper(ctx, HasLeaf ? _leaf.layout : (Rect?)null);

        private void OnLeafMoved(GeometryChangedEvent e) => _paper.MarkDirtyRepaint();

        /// <summary>A dica de toque: a tecla (ou o botão do gamepad) e o texto (HTML: He("A"), GWDLG.legenda).</summary>
        public void SetTap(string glyph, bool pad, string text)
        {
            if (_screen == null) OnEnable();
            HudKeyLabel.Set(_tapKey, "A", glyph ?? "", pad);
            _tapText.text = text ?? "";
        }

        /// <summary>
        /// Mostra o cartão; o toque chama <paramref name="onClose"/> uma vez e fecha. Com <paramref name="number"/>, a folha
        /// do calendário; sem ele, o <paramref name="title"/> (HTML: linha == null).
        /// </summary>
        public void Show(string number, string title, string date, string line, Action onClose)
        {
            if (_screen == null) OnEnable();
            _number.text = number ?? "";
            _leaf.style.display = number != null ? DisplayStyle.Flex : DisplayStyle.None;
            _title.text = title ?? "";
            _title.style.display = number != null ? DisplayStyle.None : DisplayStyle.Flex;
            _date.text = (date ?? "").ToUpperInvariant(); // HTML: text-transform
            _line.text = line ?? "";
            _line.style.display = string.IsNullOrEmpty(line) ? DisplayStyle.None : DisplayStyle.Flex;
            _tap.AddToClassList(TapHiddenClass);
            _onClose = onClose;
            _shownAt = Time.unscaledTime;
            _screen.RemoveFromClassList(HiddenClass);
            _paper.MarkDirtyRepaint();
        }

        /// <summary>Continua, se o cartão já aceita o toque (HTML: end, só com ok).</summary>
        public void Press()
        {
            if (!Shown || Time.unscaledTime - _shownAt < AcceptDelay) return;
            var then = _onClose;
            _onClose = null;
            _screen.AddToClassList(HiddenClass);
            then?.Invoke();
        }

        private void OnPointerDown(PointerDownEvent e) => Press();

        private void Update()
        {
            if (!Shown) return;
            if (!TapShown && Time.unscaledTime - _shownAt >= TapHintDelay) _tap.RemoveFromClassList(TapHiddenClass);
            var k = Keyboard.current;
            var pad = Gamepad.current;
            // HTML: kd aceita "a", Enter e Espaço (sem repetição); o A do gamepad.
            if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame ||
                              k.spaceKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) ||
                pad != null && pad.buttonSouth.wasPressedThisFrame)
                Press();
        }
    }
}
