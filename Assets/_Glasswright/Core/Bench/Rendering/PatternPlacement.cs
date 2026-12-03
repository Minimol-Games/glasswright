using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// Uma camada de padrão numa região: qual textura e o deslocamento (px da arte) da repetição. A escala depende da
    /// escala da arte e fica com quem desenha.
    /// </summary>
    public readonly struct PatternPlacement
    {
        public PatternPlacement(GlassPattern pattern, double2 offset)
        {
            Pattern = pattern;
            Offset = offset;
        }

        public GlassPattern Pattern { get; }

        /// <summary>Translação do padrão (HTML: DOMMatrix().translate(ox, oy)), cada eixo em [0, 200).</summary>
        public double2 Offset { get; }
    }
}
