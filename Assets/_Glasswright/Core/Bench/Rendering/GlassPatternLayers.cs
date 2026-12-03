using System.Collections.Generic;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · as camadas de padrão de uma região do desenho, na ordem em que o HTML as pinta, com o deslocamento de
    /// cada uma. HTML: bancada Ei; o gerador é C2(índice·7919 + 13) e cada padrão com transformação consome dois
    /// sorteios (ox, oy) × 200. A hachura do pintado não tem transformação e não sorteia.
    /// </summary>
    public static class GlassPatternLayers
    {
        public static IReadOnlyList<PatternPlacement> For(string glassType, int regionIndex)
        {
            var rnd = new CutRandom(unchecked((uint)(regionIndex * 7919 + 13)));
            var layers = new List<PatternPlacement>(3);
            switch (glassType)
            {
                case "opalescente":
                    layers.Add(Next(GlassPattern.OpalescentClouds, rnd));
                    layers.Add(Next(GlassPattern.OpalescentStreaks, rnd));
                    break;
                case "martelado":
                    layers.Add(Next(GlassPattern.Hammered, rnd));
                    break;
                case "pintado":
                    layers.Add(new PatternPlacement(GlassPattern.PaintedHatch, double2.zero));
                    break;
                case "joia":
                    break;
                default: // catedral, dupla_face e qualquer outro
                    layers.Add(Next(GlassPattern.Cathedral, rnd));
                    break;
            }
            layers.Add(Next(GlassPattern.SoftLight, rnd));
            return layers;
        }

        private static PatternPlacement Next(GlassPattern pattern, CutRandom rnd)
        {
            var x = rnd.Next() * 200;
            var y = rnd.Next() * 200;
            return new PatternPlacement(pattern, new double2(x, y));
        }
    }
}
