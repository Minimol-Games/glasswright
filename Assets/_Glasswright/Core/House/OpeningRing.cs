using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// O anel de parede em volta do vão da janela, em metros: os pontos da silhueta (os <see cref="Inner"/> primeiros)
    /// seguidos dos da borda, e os triângulos em sentido anti-horário (y para cima).
    /// </summary>
    public sealed class OpeningRing
    {
        public OpeningRing(IReadOnlyList<double2> points, IReadOnlyList<int> triangles, int inner)
        {
            Points = points;
            Triangles = triangles;
            Inner = inner;
        }

        public IReadOnlyList<double2> Points { get; }
        public IReadOnlyList<int> Triangles { get; }
        public int Inner { get; }
    }
}
