using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Hud
{
    /// <summary>
    /// C13 · o botão de latão no canto de baixo da bancada, "↑ Levantar da mesa", que volta à oficina sem acabar o vitral
    /// (HTML: #gwBenchBack, visível com #gwHost.bench; o clique chama GW.closeBench(!1)). Só mostra e avisa o clique.
    /// </summary>
    public sealed class BenchBackView : MonoBehaviour
    {
        private const string HiddenClass = "gw-levantar--oculto";

        [SerializeField] private UIDocument _document;

        private Button _button;

        /// <summary>O botão foi apertado.</summary>
        public event Action Clicked;

        internal bool Shown => _button != null && !_button.ClassListContains(HiddenClass);

        internal string Text => _button?.text;

        private void OnEnable()
        {
            var root = _document != null ? _document.rootVisualElement : null;
            _button = root?.Q<Button>("levantar");
            if (_button != null) _button.clicked += Click;
        }

        private void OnDisable()
        {
            if (_button != null) _button.clicked -= Click;
        }

        /// <summary>Mostra o botão com <paramref name="text"/>, ou o esconde (fora da bancada).</summary>
        public void Show(bool on, string text = null)
        {
            if (_button == null) OnEnable();
            if (_button == null) return;
            if (text != null) _button.text = text;
            _button.EnableInClassList(HiddenClass, !on);
        }

        /// <summary>O clique do botão (também usado pelos testes).</summary>
        internal void Click()
        {
            if (Shown) Clicked?.Invoke();
        }
    }
}
