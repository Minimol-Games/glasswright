using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D06 · o medidor da solda: segurando o ferro na junta, o ponteiro dá uma volta em <see cref="Duration"/> segundos;
    /// soltar na faixa dourada dá uma gota limpa, e até ,09 fora dela ainda segura. HTML: _gwDur, _gwFaixa, _gwNota.
    /// </summary>
    public static class SolderMeter
    {
        /// <summary>Folga de cada lado da faixa dourada em que a gota ainda segura (HTML: mg = ,09).</summary>
        public const double Margin = .09;

        /// <summary>
        /// Segundos de uma volta do medidor: 1,5 (2,1 com o tutorial), ×1,6 com gestos folgados e ×2,4 sem pressa
        /// (HTML: _gwDur).
        /// </summary>
        public static double Duration(GestureTime time, bool tutorial)
        {
            var k = time switch
            {
                GestureTime.NoRush => 2.4,
                GestureTime.Relaxed => 1.6,
                _ => 1.0,
            };
            return (tutorial ? 2.1 : 1.5) * k;
        }

        /// <summary>
        /// A faixa dourada [a, b] em fração da volta: [,2; ,99] sem pressa e [,4; ,95] folgado; senão [,56; ,80], que
        /// alarga para [,52; ,84] depois de um erro na junta e para [,48; ,88] depois de dois ou com o tutorial
        /// (HTML: _gwFaixa).
        /// </summary>
        public static double2 Band(GestureTime time, bool tutorial, int errors)
        {
            if (time == GestureTime.NoRush) return new double2(.2, .99);
            if (time == GestureTime.Relaxed) return new double2(.4, .95);
            if (tutorial || errors >= 2) return new double2(.48, .88);
            return errors == 1 ? new double2(.52, .84) : new double2(.56, .80);
        }

        /// <summary>A nota de soltar o ferro na fração <paramref name="fraction"/> da volta (HTML: _gwNota).</summary>
        public static SolderGrade Grade(double2 band, double fraction)
        {
            if (fraction < band.x - Margin) return SolderGrade.Little;
            if (fraction < band.x) return SolderGrade.Good;
            if (fraction <= band.y) return SolderGrade.Clean;
            return fraction <= band.y + Margin ? SolderGrade.Good : SolderGrade.Runny;
        }

        /// <summary>A gota assenta e a junta fecha: só com a limpa e a boa (HTML: _gwSolta, _gwSenta).</summary>
        public static bool Holds(SolderGrade grade) => grade == SolderGrade.Clean || grade == SolderGrade.Good;
    }
}
