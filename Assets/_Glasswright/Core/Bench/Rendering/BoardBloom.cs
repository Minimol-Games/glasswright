using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · o bloom do vidro da mesa (HTML: ftq_bloom): a camada do vidro reduzida a um terço, desfocada 6 px e
    /// desenhada por cima em screen, mais forte com a mesa de luz acesa, no vidro que brilha mais e no pulso de quando
    /// a peça encaixa. Só com a mesa de luz ligada, fora do baixo consumo e com alguma peça assentada.
    /// </summary>
    public static class BoardBloom
    {
        /// <summary>Desvio padrão do desfoque, em px da textura reduzida (HTML: blur(6px)).</summary>
        public const int Blur = 6;

        /// <summary>Quanto dura o pulso do encaixe, em segundos (HTML: _ftqPulso, 0,9 s).</summary>
        public const double PulseSeconds = .9;

        /// <summary>Tamanho da textura do bloom para uma camada do vidro de <paramref name="layer"/> px.</summary>
        public static int2 Size(int2 layer) =>
            new int2(math.max(8, Round(layer.x / 3.0)), math.max(8, Round(layer.y / 3.0)));

        /// <summary>
        /// Alfa do bloom com a mesa de luz em <paramref name="tableLight"/> (0–1), o vidro principal do vitral
        /// (<paramref name="glassKind"/>, HTML: vidro_principal) e a idade do último pulso em segundos (null sem pulso).
        /// </summary>
        public static double Alpha(double tableLight, string glassKind, double? pulseAge)
        {
            var pulse = pulseAge.HasValue ? math.max(0, 1 - pulseAge.Value / PulseSeconds) : 0;
            return math.min(.6, (.1 + .18 * tableLight) * GlassFactor(glassKind) + .22 * pulse);
        }

        /// <summary>HTML: FTQ_FATOR_VIDRO; tipo desconhecido vale 1.</summary>
        public static double GlassFactor(string glassKind) => glassKind switch
        {
            "catedral" => 1,
            "opalescente" => .55,
            "martelado" => .8,
            "pintado" => .7,
            "joia" => 1.2,
            _ => 1,
        };

        private static int Round(double x) => (int)math.floor(x + .5);
    }
}
