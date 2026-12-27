using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace Glasswright.Framework.Input
{
    /// <summary>
    /// A08 · liga e desliga todos os gamepads para o jogo (HTML: controles.controle). Desligado, o Input System solta os
    /// botões e ninguém mais os lê, nem as Input Actions nem quem olha o Gamepad.current.
    /// </summary>
    public static class GamepadSwitch
    {
        // Só estes voltam: o Input System também desativa os aparelhos enquanto a janela está sem foco.
        private static readonly HashSet<int> TurnedOff = new HashSet<int>();

        /// <summary>Há um gamepad ligado ao jogo (HTML: R.gamepadPronto).</summary>
        public static bool Connected
        {
            get
            {
                foreach (var pad in Gamepad.all)
                    if (!TurnedOff.Contains(pad.deviceId)) return true;
                return false;
            }
        }

        /// <summary>Vale também para o gamepad que chega depois: chamar a cada quadro.</summary>
        public static void Set(bool on)
        {
            foreach (var pad in Gamepad.all)
            {
                if (on == !TurnedOff.Contains(pad.deviceId)) continue;
                if (on)
                {
                    TurnedOff.Remove(pad.deviceId);
                    InputSystem.EnableDevice(pad);
                }
                else
                {
                    TurnedOff.Add(pad.deviceId);
                    InputSystem.DisableDevice(pad);
                }
            }
            if (on) TurnedOff.Clear();
        }
    }
}
