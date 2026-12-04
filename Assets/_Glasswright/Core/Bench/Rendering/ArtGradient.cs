using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · gradiente radial do canvas (<c>createRadialGradient</c>): do círculo (<see cref="Center0"/>,
    /// <see cref="Radius0"/>) ao (<see cref="Center1"/>, <see cref="Radius1"/>), com as paradas na ordem em que foram
    /// acrescentadas.
    /// </summary>
    public sealed class ArtGradient
    {
        private readonly List<ArtColorStop> _stops = new List<ArtColorStop>();

        public ArtGradient(double2 center0, double radius0, double2 center1, double radius1)
        {
            Center0 = center0;
            Radius0 = radius0;
            Center1 = center1;
            Radius1 = radius1;
        }

        public double2 Center0 { get; }

        public double Radius0 { get; }

        public double2 Center1 { get; }

        public double Radius1 { get; }

        public IReadOnlyList<ArtColorStop> Stops => _stops;

        public void AddColorStop(double offset, ArtColor color) => _stops.Add(new ArtColorStop(offset, color));
    }
}
