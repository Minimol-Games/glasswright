using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Glasswright.UI.Hud
{
    /// <summary>
    /// E12 · a confirmação da casa: um texto e até dois botões. Nada responde nos primeiros 350 ms; Enter, Espaço, A
    /// (e o A do gamepad) apertam o botão focado; as setas e o Tab trocam o foco; Esc e B fecham (com o "não", salvo
    /// quando o foco começa no "sim"). HTML: NV.conf, #gwConf.
    /// </summary>
    public sealed class ConfirmView : MonoBehaviour
    {
        private const string HiddenClass = "gw-conf--oculto";
        private const string FocusClass = "gw-conf__botao--foco";
        private const string ButtonHiddenClass = "gw-conf__botao--oculto";

        /// <summary>HTML: performance.now() − t0 &lt; 350.</summary>
        public const float AcceptDelay = 0.35f;

        [SerializeField] private UIDocument _document;

        private VisualElement _screen;
        private Label _text;
        private Button _ok;
        private Button _no;
        private Action _onOk;
        private Action _onNo;
        private bool _focusOk;
        private bool _hasOk;
        private int _index;
        private float _shownAt;

        public bool Shown => _screen != null && !_screen.ClassListContains(HiddenClass);

        public event Action Closed;

        internal string Text => _text?.text;
        internal string OkText => _hasOk ? _ok.text : null;
        internal string NoText => _no?.text;

        /// <summary>O botão focado: 0 = o primeiro à vista.</summary>
        internal int FocusIndex => _index;

        private void OnEnable()
        {
            var root = _document.rootVisualElement;
            _screen = root.Q("conf-tela");
            _text = root.Q<Label>("conf-texto");
            _ok = root.Q<Button>("conf-ok");
            _no = root.Q<Button>("conf-nao");
            if (_ok != null) _ok.clicked += ClickOk;
            if (_no != null) _no.clicked += ClickNo;
        }

        private void OnDisable()
        {
            if (_ok != null) _ok.clicked -= ClickOk;
            if (_no != null) _no.clicked -= ClickNo;
        }

        /// <summary>
        /// Mostra a confirmação. Sem <paramref name="ok"/> fica só o "não"; <paramref name="focusOk"/> começa o foco no
        /// "sim" e faz o Esc fechar sem o "não" (HTML: o.focoOk).
        /// </summary>
        public void Show(string text, string ok, Action onOk, string no, Action onNo, bool focusOk = false)
        {
            if (_screen == null) OnEnable();
            _text.text = text ?? "";
            _hasOk = !string.IsNullOrEmpty(ok);
            _ok.text = ok ?? "";
            _ok.EnableInClassList(ButtonHiddenClass, !_hasOk);
            _no.text = no ?? "";
            _onOk = onOk;
            _onNo = onNo;
            _focusOk = focusOk && _hasOk;
            _index = _hasOk && _focusOk ? 0 : _hasOk ? 1 : 0;
            _shownAt = Time.unscaledTime;
            _screen.RemoveFromClassList(HiddenClass);
            ShowFocus();
        }

        private int Count => _hasOk ? 2 : 1;

        private bool Ready => Shown && Time.unscaledTime - _shownAt >= AcceptDelay;

        private void ShowFocus()
        {
            _ok.EnableInClassList(FocusClass, _hasOk && _index == 0);
            _no.EnableInClassList(FocusClass, _index == (_hasOk ? 1 : 0));
        }

        /// <summary>Aperta o botão focado (HTML: bs[idx].click()).</summary>
        public void PressFocused()
        {
            if (!Ready) return;
            if (_hasOk && _index == 0) Close(_onOk);
            else Close(_onNo);
        }

        /// <summary>Esc ou B (HTML: close(o.focoOk ? null : o.onNao)).</summary>
        public void Cancel()
        {
            if (!Ready) return;
            Close(_focusOk ? null : _onNo);
        }

        /// <summary>Passa o foco ao próximo botão (HTML: setas e Tab).</summary>
        public void MoveFocus()
        {
            if (!Ready) return;
            _index = (_index + 1) % Count;
            ShowFocus();
        }

        private void ClickOk()
        {
            if (Ready) Close(_onOk);
        }

        private void ClickNo()
        {
            if (Ready) Close(_onNo);
        }

        private void Close(Action then)
        {
            _onOk = _onNo = null;
            _screen.AddToClassList(HiddenClass);
            Closed?.Invoke();
            then?.Invoke();
        }

        private void Update()
        {
            if (!Shown) return;
            var k = Keyboard.current;
            var pad = Gamepad.current;
            if (k != null)
            {
                if (k.escapeKey.wasPressedThisFrame || k.bKey.wasPressedThisFrame) Cancel();
                else if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame ||
                         k.spaceKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) PressFocused();
                else if (k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame ||
                         k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame ||
                         k.tabKey.wasPressedThisFrame) MoveFocus();
            }
            if (pad != null && Shown)
            {
                if (pad.buttonEast.wasPressedThisFrame) Cancel();
                else if (pad.buttonSouth.wasPressedThisFrame) PressFocused();
                else if (pad.dpad.left.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame ||
                         pad.dpad.up.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame) MoveFocus();
            }
        }
    }
}
