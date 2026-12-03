using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · o grão do verso da peça (HTML: qn): 96 × 96 pixels cinza (200 a 254), metade com alfa 60 e metade
    /// transparentes, repetido sobre o verso. O HTML sorteia com Math.random; aqui o sorteio é o mesmo, na mesma ordem,
    /// pelo <see cref="CutRandom"/> com uma semente fixa (Docs/desvios.md, D13).
    /// </summary>
    public static class PieceBackNoise
    {
        public const int Size = 96;

        /// <summary>A semente do grão (o extrator usa a mesma no lugar do Math.random).</summary>
        public const uint Seed = 1907;

        /// <summary>Os pixels linha a linha, de cima para baixo.</summary>
        public static Texel[] Generate(uint seed)
        {
            var rng = new CutRandom(seed);
            var texels = new Texel[Size * Size];
            for (var i = 0; i < texels.Length; i++)
            {
                var gray = 200 + (int)math.floor(rng.Next() * 55);
                var alpha = rng.Next() < .5 ? 60 : 0;
                texels[i] = new Texel((byte)gray, (byte)alpha);
            }
            return texels;
        }

        /// <summary>Um pixel do grão: cinza e alfa em bytes (0–255).</summary>
        public readonly struct Texel
        {
            public Texel(byte gray, byte alpha)
            {
                Gray = gray;
                Alpha = alpha;
            }

            public byte Gray { get; }

            public byte Alpha { get; }
        }
    }
}
