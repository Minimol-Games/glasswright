using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Glasswright.UI.Hud
{
    /// <summary>
    /// C18 · o cartão do dia: fundo escuro, a folha do calendário com o número do dia, a data longa e a linha do que a
    /// manhã trouxe. Fica até o toque (clique, Enter, Espaço, A), aceito depois de 350 ms; a dica de toque aparece em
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
        private Label _tap;
        private Action _onClose;
        private float _shownAt;

        public bool Shown => _screen != null && !_screen.ClassListContains(HiddenClass);

        internal string NumberText => _number?.text;
        internal string DateText => _date?.text;
        internal string LineText => _line?.text;
        internal bool TapShown => _tap != null && !_tap.ClassListContains(TapHiddenClass);

        private void OnEnable()
        {
            var root = _document.rootVisualElement;
            _screen = root.Q("dia-tela");
            _number = root.Q<Label>("dia-numero");
            _date = root.Q<Label>("dia-data");
            _line = root.Q<Label>("dia-linha");
            _tap = root.Q<Label>("dia-toque");
            _screen?.RegisterCallback<PointerDownEvent>(OnPointerDown);
        }

        private void OnDisable() => _screen?.UnregisterCallback<PointerDownEvent>(OnPointerDown);

        /// <summary>Mostra o cartão; o toque chama <paramref name="onClose"/> uma vez e fecha.</summary>
        public void Show(string number, string date, string line, string tap, Action onClose)
        {
            if (_screen == null) OnEnable();
            _number.text = number ?? "";
            _date.text = date ?? "";
            _line.text = line ?? "";
            _line.style.display = string.IsNullOrEmpty(line) ? DisplayStyle.None : DisplayStyle.Flex;
            _tap.text = tap ?? "";
            _tap.AddToClassList(TapHiddenClass);
            _onClose = onClose;
            _shownAt = Time.unscaledTime;
            _screen.RemoveFromClassList(HiddenClass);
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
