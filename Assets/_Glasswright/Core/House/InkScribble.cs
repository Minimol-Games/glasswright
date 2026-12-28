using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>Uma linha de letra rabiscada, sempre igual para a mesma semente. HTML: Ri (LCG 9301/49297/233280).</summary>
    public static class InkScribble
    {
        /// <summary>Os trechos da linha: a pena levanta entre uma palavra e outra.</summary>
        /// <param name="start">Onde a linha começa.</param>
        /// <param name="width">O comprimento da linha.</param>
        /// <param name="seed">A semente.</param>
        /// <param name="height">Quanto a letra sobe e desce.</param>
        public static List<List<double2>> Line(double2 start, double width, int seed, double height)
        {
            double state = seed * 9301 + 49297;
            double Next() => (state = (state * 9301 + 49297) % 233280) / 233280;

            var words = new List<List<double2>>();
            var end = start.x + width;
            var x = start.x;
            var word = new List<double2> { start };
            while (x < end)
            {
                var step = 5 + Next() * 7;
                if (Next() < 0.13)
                {
                    x += 12;
                    if (word.Count > 1) words.Add(word);
                    word = new List<double2> { new double2(x, start.y) };
                    continue;
                }
                x += step;
                word.Add(new double2(math.min(x, end), start.y + (Next() - 0.5) * height * 2));
            }
            if (word.Count > 1) words.Add(word);
            return words;
        }
    }
}
