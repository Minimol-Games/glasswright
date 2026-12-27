using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// H · a rolagem dos papéis quando o texto maior não cabe (HTML: overflow auto do cssL8). A roda é do ScrollView; aqui
    /// ficam o analógico direito e PageUp e PageDown, que o HTML não tem.
    /// </summary>
    internal static class PaperScroll
    {
        private const float StickSpeed = 900f;
        private const float StickRest = 0.2f;
        private const float PageShare = 0.8f;

        public static bool Overflows(ScrollView view) => view.verticalScroller.highValue > 0.5f;

        /// <summary>Rola o papel com o analógico direito, PageUp e PageDown.</summary>
        public static void Drive(ScrollView view)
        {
            var k = Keyboard.current;
            var pages = k == null ? 0 : (k.pageDownKey.wasPressedThisFrame ? 1 : 0) - (k.pageUpKey.wasPressedThisFrame ? 1 : 0);
            var stick = Gamepad.current?.rightStick.y.ReadValue() ?? 0f;
            if (Mathf.Abs(stick) < StickRest) stick = 0f;
            if (pages == 0 && stick == 0f) return;
            By(view, pages * view.contentViewport.layout.height * PageShare - stick * StickSpeed * Time.unscaledDeltaTime);
        }

        public static void By(ScrollView view, float pixels) =>
            view.scrollOffset = new Vector2(0, Mathf.Clamp(view.scrollOffset.y + pixels, 0, Mathf.Max(0, view.verticalScroller.highValue)));

        public static void ToTop(ScrollView view) => view.scrollOffset = Vector2.zero;

        /// <summary>Traz a linha para a parte visível; a recém-criada espera ter lugar.</summary>
        public static void Reveal(ScrollView view, VisualElement line)
        {
            if (!float.IsNaN(line.layout.height) && line.layout.height > 0) view.ScrollTo(line);
            else line.RegisterCallbackOnce<GeometryChangedEvent>(_ => view.ScrollTo(line));
        }
    }
}
