using System;
using UnityEngine.Localization;

namespace Glasswright.UI.Hud
{
    /// <summary>O glifo de uma tecla lógica no teclado e no gamepad (HTML: GWGLIF, KB = Enter/Esc/Y/Q/E).</summary>
    [Serializable]
    public struct HudKeyGlyph
    {
        public string Id;
        public LocalizedString Keyboard;
        public LocalizedString Pad;
    }
}
