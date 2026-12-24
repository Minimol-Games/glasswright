using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C10 · o contorno do caixilho por onde a massa corre: os 384 anéis do cordão, igualmente espaçados pelo
    /// comprimento, com a normal de cada um, e onde a faca fica. HTML: H.puttyCurve, H.pCen, H.pNrm, n.GWmFaca.
    /// </summary>
    public sealed class PuttyOutline
    {
        // HTML: a tangente do anel sai dos vizinhos a 3 de distância, o que arredonda os cantos.
        private const int TangentReach = 3;

        private readonly double2[] _points = new double2[PuttyBead.Rings];
        private readonly double2[] _tangents = new double2[PuttyBead.Rings];
        private readonly double2[] _loop;
        private readonly double[] _lengths;
        private readonly double2 _center;

        /// <param name="loop">Os vértices do contorno fechado, em metros.</param>
        /// <param name="center">O centro da janela: diz para que lado é fora.</param>
        public PuttyOutline(IReadOnlyList<double2> loop, double2 center)
        {
            _center = center;
            _loop = new double2[loop.Count + 1];
            _lengths = new double[loop.Count + 1];
            for (var i = 0; i <= loop.Count; i++)
            {
                _loop[i] = loop[i % loop.Count];
                if (i > 0) _lengths[i] = _lengths[i - 1] + math.distance(_loop[i - 1], _loop[i]);
            }
            for (var q = 0; q < _points.Length; q++) _points[q] = PointAt((double)q / _points.Length);
            for (var q = 0; q < _points.Length; q++)
                _tangents[q] = math.normalizesafe(_points[Wrap(q + TangentReach)] - _points[Wrap(q - TangentReach)]);
        }

        /// <summary>
        /// O contorno do vitral no vão: 3 cm para dentro de cada lado, 2 cm acima do peitoril e 3 cm abaixo do alto,
        /// começando no primeiro ponto da silhueta (HTML: winPath(cx, sill + 0.02, w − 0.06, h − 0.05)).
        /// </summary>
        /// <param name="silhouette">A silhueta em pixels do desenho, com y para baixo.</param>
        /// <param name="size">A largura e a altura do desenho, em pixels.</param>
        /// <param name="layout">O vão da encomenda.</param>
        public static PuttyOutline Of(IReadOnlyList<double2> silhouette, double2 size, InstallLayout layout)
        {
            var unit = new List<double2>(silhouette.Count);
            foreach (var p in silhouette) unit.Add(new double2(p.x / size.x, 1 - p.y / size.y));
            var origin = new double2(layout.Center.x, layout.Center.y - layout.Height / 2 + 0.02);
            return new PuttyOutline(WindowOpening.Place(unit, origin, layout.Width - 0.06, layout.Height - 0.05), layout.Center);
        }

        /// <summary>O centro do anel.</summary>
        public double2 Point(int ring) => _points[ring];

        /// <summary>A direção do contorno no anel.</summary>
        public double2 Tangent(int ring) => _tangents[ring];

        /// <summary>A normal do anel no plano da janela, à direita da tangente (HTML: H.pNrm).</summary>
        public double2 Normal(int ring) => new double2(_tangents[ring].y, -_tangents[ring].x);

        /// <summary>O ponto numa fração do contorno, em voltas; pode passar de 1.</summary>
        public double2 PointAt(double turns)
        {
            var at = (turns - math.floor(turns)) * _lengths[_lengths.Length - 1];
            var i = 1;
            while (i < _lengths.Length - 1 && _lengths[i] < at) i++;
            var length = _lengths[i] - _lengths[i - 1];
            return length <= 0 ? _loop[i] : math.lerp(_loop[i - 1], _loop[i], (at - _lengths[i - 1]) / length);
        }

        /// <summary>O anel em que uma posição cai.</summary>
        public static int RingAt(double turns) =>
            (int)math.floor((turns - math.floor(turns)) * PuttyBead.Rings) % PuttyBead.Rings;

        /// <summary>
        /// O giro da faca no plano da janela, em radianos: o cabo aponta para fora e fica para trás do movimento
        /// (HTML: alvo, em n.GWmFaca).
        /// </summary>
        /// <param name="speed">0 parada; a partir de 1/3 o cabo já se deita por inteiro (HTML: vel).</param>
        public double KnifeAngle(double turns, int direction, double speed)
        {
            var ring = RingAt(turns);
            var handle = Outward(ring) * 0.8 - Tangent(ring) * (direction * 0.6 * math.min(1, speed * 3));
            return math.atan2(handle.y, handle.x) - math.PI_DBL / 2;
        }

        /// <summary>
        /// O quanto o cabo se levanta para quem olha, em radianos; embaixo mais, ou o peitoril o esconderia
        /// (HTML: H.knife.rotation.x).
        /// </summary>
        public double KnifeLift(double turns, double speed) =>
            0.3 + 0.25 * math.saturate(speed) + 0.8 * math.max(0, -Outward(RingAt(turns)).y);

        /// <summary>
        /// O ponto de um contorno fechado mais perto de <paramref name="p"/>, em voltas, pela projeção em cada trecho e
        /// não pelo vértice (HTML: uT e bd).
        /// </summary>
        public static double Nearest(IReadOnlyList<double2> loop, double2 p, out double distance)
        {
            distance = double.PositiveInfinity;
            var turns = 0.0;
            for (var i = 0; i < loop.Count; i++)
            {
                var a = loop[i];
                var side = loop[(i + 1) % loop.Count] - a;
                var squared = math.lengthsq(side);
                var t = squared <= 0 ? 0 : math.saturate(math.dot(p - a, side) / squared);
                var d = math.distance(a + side * t, p);
                if (d >= distance) continue;
                distance = d;
                turns = (i + t) / loop.Count;
            }
            return turns;
        }

        private double2 Outward(int ring)
        {
            var n = Normal(ring);
            return math.dot(_points[ring] - _center, n) >= 0 ? n : -n;
        }

        private static int Wrap(int q) => (q + PuttyBead.Rings) % PuttyBead.Rings;
    }
}
