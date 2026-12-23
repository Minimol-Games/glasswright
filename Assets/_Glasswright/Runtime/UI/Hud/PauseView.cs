using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Glasswright.UI.Hud
{
    /// <summary>
    /// E11 · a pausa da casa: o cartão de papel com o título, a linha do saldo, do nome na cidade e da data, os botões
    /// (Continuar, Caderno, Arrumar a oficina, Controles), o "Sair é seguro" e a ajuda das teclas, que o Controles abre
    /// e fecha. O foco começa no primeiro botão; as setas (e o Tab) trocam o foco em roda; Enter, Espaço e A apertam;
    /// Esc e B fecham. HTML: #gwPause, NV.pause, os ouvintes de clique e de tecla do #gwPause.
    /// </summary>
    public sealed class PauseView : MonoBehaviour
    {
        private const string HiddenClass = "gw-pausa--oculta";
        private const string FocusClass = "gw-pausa__botao--foco";
        private const string HelpOnClass = "gw-pausa__ajuda--on";

        // HTML: .coin, var(--gw-latao) com o aro de dentro var(--gw-latao-escuro).
        private static readonly Color Coin = new Color(226 / 255f, 184 / 255f, 102 / 255f);
        private static readonly Color CoinRing = new Color(154 / 255f, 116 / 255f, 50 / 255f);

        [SerializeField] private UIDocument _document;

        private VisualElement _screen;
        private Label _title;
        private Label _meta;
        private Label _safe;
        private Label _help;
        private Button[] _buttons = new Button[0];
        private Action<PauseChoice> _onChoice;
        private int _index;
        private int _shownFrame = -1;

        public bool Shown => _screen != null && !_screen.ClassListContains(HiddenClass);

        /// <summary>A pausa fechou (antes da escolha correr).</summary>
        public event Action Closed;

        internal string TitleText => _title?.text;
        internal string MetaText => _meta?.text;
        internal string SafeText => _safe?.text;
        internal string HelpText => _help?.text;
        internal bool HelpShown => _help != null && _help.ClassListContains(HelpOnClass);
        internal int FocusIndex => _index;
        internal string ButtonText(int i) => _buttons[i].text;
        internal int ButtonCount => _buttons.Length;

        private void OnEnable()
        {
            var root = _document != null ? _document.rootVisualElement : null;
            if (root == null) return;
            _screen = root.Q("pausa-tela");
            _title = root.Q<Label>("pausa-titulo");
            _meta = root.Q<Label>("pausa-meta");
            _safe = root.Q<Label>("pausa-seguro");
            _help = root.Q<Label>("pausa-ajuda");
            _buttons = new[]
            {
                root.Q<Button>("pausa-continuar"), root.Q<Button>("pausa-caderno"),
                root.Q<Button>("pausa-arrumar"), root.Q<Button>("pausa-controles"),
            };
            for (var i = 0; i < _buttons.Length; i++)
            {
                var n = i;
                _buttons[i].clicked += () => Press(n);
            }
            var coin = root.Q("pausa-moeda");
            if (coin != null) coin.generateVisualContent += DrawCoin;
        }

        /// <summary>Os textos fixos: o título, os quatro botões, o "Sair é seguro" e a ajuda das teclas.</summary>
        public void SetTexts(string title, string[] buttons, string safe, string help)
        {
            if (_screen == null) OnEnable();
            _title.text = title ?? "";
            for (var i = 0; i < _buttons.Length && i < buttons.Length; i++) _buttons[i].text = buttons[i] ?? "";
            _safe.text = safe ?? "";
            _help.text = help ?? "";
        }

        /// <summary>Abre a pausa com a linha de estado; a ajuda fecha e o foco vai ao "Continuar" (HTML: NV.pause(!0)).</summary>
        public void Show(string meta, Action<PauseChoice> onChoice)
        {
            if (_screen == null) OnEnable();
            _meta.text = meta ?? "";
            _onChoice = onChoice;
            _help.RemoveFromClassList(HelpOnClass);
            _index = 0;
            _shownFrame = Time.frameCount;
            _screen.RemoveFromClassList(HiddenClass);
            ShowFocus();
        }

        // A tecla que abriu a pausa não a fecha no mesmo quadro.
        private bool Ready => Shown && Time.frameCount != _shownFrame;

        private void ShowFocus()
        {
            for (var i = 0; i < _buttons.Length; i++) _buttons[i].EnableInClassList(FocusClass, i == _index);
        }

        /// <summary>Aperta o botão de índice <paramref name="i"/> (o clique do HTML).</summary>
        internal void Press(int i)
        {
            if (!Shown) return;
            _index = i;
            ShowFocus();
            switch (i)
            {
                case 0: Close(PauseChoice.Continue); break;
                case 1: Close(PauseChoice.Notebook); break;
                case 2: Close(PauseChoice.Tidy); break;
                default: _help.ToggleInClassList(HelpOnClass); break; // HTML: ajuda, #gwHelp.classList.toggle("on")
            }
        }

        /// <summary>Esc ou B: fecha sem escolher outra coisa (HTML: NV.pause(!1)).</summary>
        public void Cancel()
        {
            if (Ready) Close(PauseChoice.Continue);
        }

        /// <summary>Passa o foco ao botão seguinte ou anterior, em roda (HTML: ArrowDown/ArrowUp).</summary>
        internal void MoveFocus(int direction)
        {
            if (!Shown) return;
            _index = (_index + direction + _buttons.Length) % _buttons.Length;
            ShowFocus();
        }

        private void Close(PauseChoice choice)
        {
            var then = _onChoice;
            _onChoice = null;
            _screen.AddToClassList(HiddenClass);
            Closed?.Invoke();
            then?.Invoke(choice);
        }

        private void Update()
        {
            if (!Ready) return;
            var k = Keyboard.current;
            var pad = Gamepad.current;
            if (k != null)
            {
                if (k.escapeKey.wasPressedThisFrame || k.bKey.wasPressedThisFrame) Cancel();
                else if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame ||
                         k.spaceKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) Press(_index);
                else if (k.downArrowKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame) MoveFocus(1);
                else if (k.upArrowKey.wasPressedThisFrame) MoveFocus(-1);
            }
            if (pad != null && Shown)
            {
                if (pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame) Cancel();
                else if (pad.buttonSouth.wasPressedThisFrame) Press(_index);
                else if (pad.dpad.down.wasPressedThisFrame) MoveFocus(1);
                else if (pad.dpad.up.wasPressedThisFrame) MoveFocus(-1);
            }
        }

        private static void DrawCoin(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.width;
            if (size <= 0) return;
            var p = ctx.painter2D;
            var c = new Vector2(size / 2, size / 2);
            p.fillColor = CoinRing;
            p.BeginPath();
            p.Arc(c, size / 2, Angle.Degrees(0), Angle.Degrees(360));
            p.Fill();
            p.fillColor = Coin;
            p.BeginPath();
            p.Arc(c, size / 2 - size * 0.14f, Angle.Degrees(0), Angle.Degrees(360));
            p.Fill();
        }
    }
}
