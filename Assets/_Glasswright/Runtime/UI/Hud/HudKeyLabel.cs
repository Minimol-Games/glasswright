using UnityEngine.UIElements;

namespace Glasswright.UI.Hud
{
    /// <summary>O desenho de uma tecla ou de um botão do controle numa pílula (HTML: .k, .gp, .kl, .ka).</summary>
    internal static class HudKeyLabel
    {
        public static void Set(Label key, string id, string glyph, bool pad)
        {
            key.text = glyph;
            key.AddToClassList("gw-key");
            key.EnableInClassList("gw-key--pad", pad);
            key.EnableInClassList("gw-key--wide", pad && glyph.Length > 1);
            key.EnableInClassList("gw-key--a", id == "A");
        }
    }
}
