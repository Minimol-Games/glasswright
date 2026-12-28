using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C05 · os grãos de poeira suspensos na luz. Cada um sai de um ponto do vão, segue devagar na direção da luz com um
    /// balanço próprio e, no fim do caminho, recomeça. Coordenadas no plano do vão: x e y nele, com a origem no centro.
    /// HTML: bh (loja, oficina e cliente) e xf (gramofone e memórias), que fazem a mesma conta.
    /// </summary>
    public sealed class DustMotes
    {
        private readonly double2[] _start;
        private readonly double3[] _own; // o ponto do caminho, a fase do balanço e o ritmo
        private readonly double _length, _speed, _lowest;
        private readonly double2 _sway;

        /// <param name="count">Quantos grãos.</param>
        /// <param name="size">A largura e a altura de onde eles saem, em metros.</param>
        /// <param name="length">O caminho até recomeçar, em metros.</param>
        /// <param name="speed">O avanço de um grão de ritmo 1, em metros por segundo.</param>
        /// <param name="sway">O balanço em x e em y, em metros.</param>
        /// <param name="lowest">O y do chão: nenhum grão desce dali.</param>
        /// <param name="seed">A semente do sorteio (o HTML usa Math.random).</param>
        public DustMotes(int count, double2 size, double length, double speed, double2 sway, double lowest, uint seed)
        {
            _length = length;
            _speed = speed;
            _sway = sway;
            _lowest = lowest;
            _start = new double2[count];
            _own = new double3[count];
            var random = new Random(seed);
            for (var i = 0; i < count; i++)
            {
                _start[i] = (random.NextDouble2() - 0.5) * size;
                _own[i] = new double3(random.NextDouble() * length, random.NextDouble() * 6.28, 0.3 + random.NextDouble());
            }
        }

        public int Count => _start.Length;

        /// <summary>Onde está o grão <paramref name="i"/>, com a luz na direção <paramref name="light"/> (unitária).</summary>
        public double3 At(int i, double3 light, double seconds)
        {
            var own = _own[i];
            var along = (own.x + seconds * _speed * own.z) % _length;
            var p = light * along;
            p.x += _start[i].x + math.sin(seconds * 0.3 * own.z + own.y) * _sway.x;
            p.y = math.max(_lowest, p.y + _start[i].y + math.cos(seconds * 0.23 * own.z + own.y) * _sway.y);
            return p;
        }
    }
}
