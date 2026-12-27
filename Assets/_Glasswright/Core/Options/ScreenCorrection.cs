using System;
using Glasswright.Core.Content;
using Glasswright.Core.State;
using Unity.Mathematics;

namespace Glasswright.Core.Options
{
    /// <summary>
    /// H · a correção de cor (daltonismo) e o brilho da imagem, pelas opções. HTML: GW102_CB e gw102_aplica, na ordem
    /// do filtro: a matriz, sobre as cores lineares, e depois o brilho, sobre os bytes sRGB.
    /// </summary>
    public readonly struct ScreenCorrection : IEquatable<ScreenCorrection>
    {
        public ScreenCorrection(double3x3 matrix, double brightness)
        {
            Matrix = matrix;
            Brightness = brightness;
        }

        public static ScreenCorrection None { get; } = new ScreenCorrection(double3x3.identity, 1);

        /// <summary>A matriz das cores lineares; a identidade sem correção.</summary>
        public double3x3 Matrix { get; }

        /// <summary>O fator do brilho, 1 a 100%.</summary>
        public double Brightness { get; }

        public bool CorrectsColor => !Matrix.Equals(double3x3.identity);

        public static ScreenCorrection From(GameState s, IGameContent c) => new ScreenCorrection(
            MatrixOf(OptionsFlow.Value(s, c, OptionsCatalog.ColorCorrection)),
            BrightnessOf(OptionsFlow.Value(s, c, OptionsCatalog.Brightness)));

        // HTML: GW102_CB.
        private static double3x3 MatrixOf(string kind) => kind switch
        {
            "protan" => new double3x3(1, 0, 0, 0.4789, 0.4769, 0.0442, 0.5973, -0.6887, 1.0914),
            "deutan" => new double3x3(1.4366, -0.6314, 0.1948, 0, 1, 0, -0.1842, 0.1863, 0.9979),
            "tritan" => new double3x3(0.7412, -0.4072, 0.6660, 0.0751, 0.5852, 0.3397, 0, 0, 1),
            _ => double3x3.identity,
        };

        // HTML: +op("visual.brilho") || 100.
        private static double BrightnessOf(string percent) => int.TryParse(percent, out var p) && p > 0 ? p / 100.0 : 1;

        public bool Equals(ScreenCorrection other) => Matrix.Equals(other.Matrix) && Brightness.Equals(other.Brightness);

        public override bool Equals(object obj) => obj is ScreenCorrection other && Equals(other);

        public override int GetHashCode() => Matrix.GetHashCode() ^ Brightness.GetHashCode();
    }
}
