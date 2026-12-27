using System;
using Glasswright.Framework.Input;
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

        /// <summary>O texto do glifo: a tecla ou o botão, com o nome dele no controle em uso (A08).</summary>
        public string Text(bool pad)
        {
            var s = pad ? Pad : Keyboard;
            if (s == null || s.IsEmpty) return pad ? PadButtons.Name(Id) : Id;
            return pad ? PadButtons.Name(s.GetLocalizedString()) : s.GetLocalizedString();
        }
    }
}
