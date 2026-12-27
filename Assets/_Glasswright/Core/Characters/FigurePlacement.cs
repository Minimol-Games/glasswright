using Unity.Mathematics;

namespace Glasswright.Core.Characters
{
    /// <summary>
    /// F02 · onde a figura e o balão ficam na tela, a partir do pé e da cabeça projetados pela câmera (em pixels da
    /// interface, y para baixo). HTML: GWFIG.tick.
    /// </summary>
    public readonly struct FigurePlacement
    {
        // HTML: Math.max(60, …): a figura nunca some de tão longe.
        private const double MinHeight = 60;

        // O desenho tem 400×1000; a pessoa ocupa 884 e os pés ficam em 96,2% da altura.
        private const double DrawnHeight = 884.0 / 1000;
        private const double Aspect = 0.4;
        private const double FeetAt = 0.962;

        private readonly double2 _feet;
        private readonly double _height;

        public FigurePlacement(double2 feet, double2 head)
        {
            _feet = feet;
            _height = math.max(MinHeight, feet.y - head.y);
            Size = new double2(Aspect, 1) * (_height / DrawnHeight);
            Position = feet - Size * new double2(0.5, FeetAt);
        }

        /// <summary>O tamanho do desenho inteiro, com a sombra.</summary>
        public double2 Size { get; }

        /// <summary>O canto de cima à esquerda do desenho.</summary>
        public double2 Position { get; }

        /// <summary>
        /// O balão de tamanho <paramref name="size"/> numa tela <paramref name="screen"/>: preso acima da cabeça, ou ao
        /// lado se não couber. <paramref name="tail"/> é a distância do bico à borda esquerda (acima) ou de cima (ao lado).
        /// </summary>
        public double2 Balloon(double2 size, double2 screen, out BalloonSide side, out double tail)
        {
            var top = _feet.y - _height;
            if (top - 16 - size.y >= 8)
            {
                side = BalloonSide.Above;
                var left = math.min(math.max(_feet.x - size.x / 2, 10), screen.x - size.x - 10);
                tail = math.min(math.max(_feet.x - left, 22), size.x - 22);
                return new double2(left, top - 16 - size.y);
            }
            var shoulder = _height * 0.14;
            side = _feet.x + shoulder + size.x + 24 < screen.x ? BalloonSide.Right : BalloonSide.Left;
            var mouth = top + _height * 0.1;
            var y = math.min(math.max(mouth - size.y / 2, 10), screen.y - size.y - 10);
            tail = math.min(math.max(mouth - y, 18), size.y - 18);
            return new double2(side == BalloonSide.Right ? _feet.x + shoulder + 16 : _feet.x - shoulder - 16 - size.x, y);
        }
    }
}
