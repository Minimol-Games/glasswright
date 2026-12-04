using UnityEngine;

namespace Glasswright.Framework.Input
{
    /// <summary>
    /// A08 · um cursor virtual levado pelo gamepad (HTML: gp-cursor), para a UI desenhar sem conhecer quem o move.
    /// </summary>
    public interface IVirtualCursor
    {
        /// <summary>Onde o cursor está, em pixels da janela (y para cima).</summary>
        Vector2 ScreenPixel { get; }

        /// <summary>Pixels da janela por px lógico da tela (o anel tem 32 px lógicos).</summary>
        float PixelScale { get; }

        /// <summary>O cursor aparece (HTML: .gp-cursor.visivel).</summary>
        bool Visible { get; }

        /// <summary>O botão do cursor está apertado (HTML: .gp-cursor.apertado).</summary>
        bool Pressed { get; }
    }
}
