using Glasswright.Framework.Input;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Hud
{
    /// <summary>
    /// A08 · desenha o cursor virtual do gamepad (HTML: .gp-cursor): anel dourado de 32 px lógicos que aparece com
    /// o cursor e encolhe com o botão apertado. Só mostra; quem move o cursor é o <see cref="IVirtualCursor"/> ligado
    /// no Inspector (um componente que implementa a interface).
    /// </summary>
    public sealed class GamepadCursorView : MonoBehaviour
    {
        private const string VisibleClass = "gp-cursor--visible";
        private const string PressedClass = "gp-cursor--pressed";

        [SerializeField] private UIDocument _document;

        [Tooltip("O componente que move o cursor (implementa IVirtualCursor).")]
        [SerializeField] private MonoBehaviour _source;

        private IVirtualCursor _cursor;
        private VisualElement _element;

        private void OnEnable()
        {
            _cursor = _source as IVirtualCursor;
            _element = _document != null ? _document.rootVisualElement?.Q("gp-cursor") : null;
        }

        private void LateUpdate()
        {
            if (_element == null || _element.panel == null) return;
            var visible = _cursor != null && _cursor.Visible;
            _element.EnableInClassList(VisibleClass, visible);
            _element.EnableInClassList(PressedClass, visible && _cursor.Pressed);
            if (_cursor == null) return;
            // A janela tem y para cima; o painel, para baixo.
            var pixel = _cursor.ScreenPixel;
            var at = RuntimePanelUtils.ScreenToPanel(_element.panel, new Vector2(pixel.x, Screen.height - pixel.y));
            var probe = RuntimePanelUtils.ScreenToPanel(_element.panel,
                new Vector2(pixel.x + _cursor.PixelScale * 100, Screen.height - pixel.y));
            var k = (probe.x - at.x) / 100;
            _element.style.left = at.x;
            _element.style.top = at.y;
            _element.style.scale = new Scale(new Vector3(k, k, 1));
        }

        private void OnValidate()
        {
            if (_source != null && !(_source is IVirtualCursor)) _source = null;
        }
    }
}
