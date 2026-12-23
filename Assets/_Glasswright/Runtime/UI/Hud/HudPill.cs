using System;

namespace Glasswright.UI.Hud
{
    /// <summary>
    /// Uma pílula de controle da casa: as teclas (ids lógicos A, B, LB, RB) e o texto. Com uma tecla só, o clique faz o
    /// que a tecla faz (HTML: Z0, v9.3 Q2 #5); com duas, não clica.
    /// </summary>
    public readonly struct HudPill
    {
        public readonly string[] Keys;
        public readonly string Text;
        public readonly Action OnClick;

        public HudPill(string[] keys, string text, Action onClick)
        {
            Keys = keys;
            Text = text;
            OnClick = onClick;
        }
    }
}
