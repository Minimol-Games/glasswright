using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D10 · o rótulo do girar (HTML: A5.desenhar, a pílula acima do arco com this.o.rotulo()): "LB · RB" no gamepad,
    /// ou a tecla com "botão direito" (p.t06.girarDica(S1("girar"))) no teclado e mouse. A pílula, em px da mesa: 34 de
    /// altura, raio 17, o texto (DM Sans 800 20 px) mais 22, fundo rgba(19, 17, 27, ,88) e tinta #F6D88F.
    /// </summary>
    public static class GestureLabel
    {
        /// <summary>A altura e o raio da pílula (HTML: roundRect(…, 34, 17)).</summary>
        public const double Height = 34, Radius = 17;

        /// <summary>A margem do texto de cada lado (HTML: measureText(d).width + 22).</summary>
        public const double Padding = 11;

        /// <summary>O corpo do texto (HTML: 800 20px DM Sans).</summary>
        public const double FontSize = 20;

        /// <summary>A tecla do girar no teclado (HTML: S1("girar"), o R sem remapeamento).</summary>
        public const string RotateKey = "R";

        /// <summary>O rótulo do gamepad (HTML: P3() ? "LB · RB").</summary>
        public const string GamepadText = "LB · RB";

        /// <summary>
        /// O texto já pronto no gamepad, ou null no teclado, que usa a chave bench.gesture.rotate com <see cref="RotateKey"/>.
        /// </summary>
        public static string FixedText(bool gamepad) => gamepad ? GamepadText : null;

        /// <summary>
        /// A escala da pílula na tela: quantos px da tela lógica valem um px da mesa, pela distância entre
        /// <paramref name="at"/> e o ponto 100 px à direita, já passados para a tela.
        /// </summary>
        public static double Scale(double2 at, double2 atPlus100) => math.distance(at, atPlus100) / 100;
    }
}
