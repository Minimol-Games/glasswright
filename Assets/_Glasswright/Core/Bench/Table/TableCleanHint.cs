using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D03 · a dica de limpar (HTML: gw103_dicaLimpar, P0 #15): apertar uma peça suja na bandeja não a pega; um papelzinho
    /// explica o pano, 60 px acima do ponteiro (no mínimo a 120 px do topo), por 2,6 s, no máximo a cada 2,5 s.
    /// </summary>
    public sealed class TableCleanHint
    {
        /// <summary>O intervalo mínimo entre duas dicas (HTML: performance.now() − t &lt; 2500).</summary>
        public const double Cooldown = 2.5;

        /// <summary>Quanto o papel fica à vista (HTML: ftx_papelzinho(…, 2600)).</summary>
        public const double Seconds = 2.6;

        /// <summary>Quanto acima do ponteiro e o topo mínimo (HTML: max(120, m.y − 60)).</summary>
        public const double Lift = 60, MinY = 120;

        /// <summary>O ponteiro de quando falta (HTML: R.mouse || { x: 960, y: 540 }).</summary>
        public static readonly double2 DefaultPointer = new double2(960, 540);

        private double? _last;

        /// <summary>
        /// A dica pode sair agora (<paramref name="now"/> em s): sim na primeira e depois de 2,5 s da última que saiu; a
        /// que sai marca a hora.
        /// </summary>
        public bool TryShow(double now)
        {
            if (_last.HasValue && now - _last.Value < Cooldown) return false;
            _last = now;
            return true;
        }

        /// <summary>Onde fica o papel para o ponteiro em <paramref name="pointer"/> (px lógicos), ou o meio sem ele.</summary>
        public static double2 At(double2? pointer)
        {
            var m = pointer ?? DefaultPointer;
            return new double2(m.x, math.max(MinY, m.y - Lift));
        }
    }
}
