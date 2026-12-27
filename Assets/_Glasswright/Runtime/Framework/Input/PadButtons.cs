using Glasswright.Core.Options;
using UnityEngine.InputSystem;

namespace Glasswright.Framework.Input
{
    /// <summary>A08 · o nome dos botões no controle em uso (HTML: mo(gamepad.id) e Z8).</summary>
    public static class PadButtons
    {
        private static Gamepad _known;
        private static PadFamily _family;

        /// <summary>A marca do último controle usado; sem controle, Xbox.</summary>
        public static PadFamily Family
        {
            get
            {
                var pad = Gamepad.current;
                if (ReferenceEquals(pad, _known)) return _family;
                _known = pad;
                _family = pad == null ? PadFamily.Xbox : FamilyOf(pad);
                return _family;
            }
        }

        /// <summary>O nome, no controle em uso, do botão que no Xbox se chama <paramref name="xbox"/>.</summary>
        public static string Name(string xbox) => PadButtonNames.Of(Family, xbox);

        private static PadFamily FamilyOf(InputDevice pad)
        {
            var d = pad.description;
            return PadButtonNames.FamilyOf(string.Join(" ", pad.layout, d.interfaceName, d.manufacturer, d.product));
        }
    }
}
