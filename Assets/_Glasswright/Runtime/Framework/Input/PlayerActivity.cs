using UnityEngine;
using UnityEngine.InputSystem;

namespace Glasswright.Framework.Input
{
    /// <summary>A11 · o jogador mexeu em algum controle neste quadro, para o tempo de jogo (HTML: notarEntrada).</summary>
    public static class PlayerActivity
    {
        // Abaixo disto é folga do direcional, não movimento.
        private const float StickMove = 0.3f;

        public static bool ThisFrame()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.isPressed) return true;
            var mouse = Mouse.current;
            if (mouse != null && (mouse.delta.ReadValue() != Vector2.zero || mouse.scroll.ReadValue() != Vector2.zero
                || mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed)) return true;
            var pad = Gamepad.current;
            if (pad == null) return false;
            if (pad.leftStick.ReadValue().magnitude > StickMove || pad.rightStick.ReadValue().magnitude > StickMove
                || pad.dpad.ReadValue() != Vector2.zero || pad.leftTrigger.isPressed || pad.rightTrigger.isPressed) return true;
            return pad.buttonSouth.isPressed || pad.buttonEast.isPressed || pad.buttonWest.isPressed || pad.buttonNorth.isPressed
                || pad.leftShoulder.isPressed || pad.rightShoulder.isPressed || pad.startButton.isPressed || pad.selectButton.isPressed
                || pad.leftStickButton.isPressed || pad.rightStickButton.isPressed;
        }
    }
}
