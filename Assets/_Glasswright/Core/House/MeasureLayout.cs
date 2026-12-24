using Glasswright.Core.Glass;
using Glasswright.Core.Windows;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C09 · onde cada cota corre sobre a janela, em metros no plano da parede (x para a direita, y para cima), e a
    /// câmera que a enquadra. HTML: lines em ln("medicao") e H.CAM.med.
    /// </summary>
    public sealed class MeasureLayout
    {
        private readonly double2 _origin;
        private readonly int _widthCm;

        /// <param name="shape">A forma do vitral da encomenda.</param>
        /// <param name="origin">O centro do vão em x e a altura do peitoril (HTML: H.win.cx, sill).</param>
        public MeasureLayout(WindowShape shape, double2 origin)
        {
            _origin = origin;
            _widthCm = WindowSize.Of(shape).Width;
            Width = shape.Width * GlassRules.MetersPerPixel;
            Height = shape.Height * GlassRules.MetersPerPixel;
            // HTML: ySp = sill + h·(1 − ys/H).
            SpringY = shape.SpringY > 0 ? origin.y + Height * (1 - shape.SpringY / shape.Height) : origin.y;
        }

        public double Width { get; }

        public double Height { get; }

        /// <summary>A altura da nascente do arco; o peitoril fora dos arcos (HTML: ySp).</summary>
        public double SpringY { get; }

        /// <summary>O centro do vão, para onde a câmera olha de frente (HTML: r.cx, cy).</summary>
        public double2 Center => new double2(_origin.x, _origin.y + Height / 2);

        /// <summary>
        /// O campo de visão vertical, em graus, da câmera a 6,6 m da janela (HTML: max(16, 2·atan((big + 0,75)/2/6,6))).
        /// </summary>
        public double CameraFieldOfView =>
            math.max(16, math.degrees(2 * math.atan((math.max(Height, Width * 9 / 16) + 0.75) / 2 / 6.6)));

        /// <summary>De onde o instrumento é preso até a medida certa (o raio: o curso inteiro do compasso).</summary>
        public (double2 Start, double2 End) Line(DimensionKind kind)
        {
            var left = _origin.x - Width / 2;
            var top = _origin.y + Height;
            switch (kind)
            {
                case DimensionKind.Width:
                    return (new double2(left, _origin.y + 0.1), new double2(left + Width, _origin.y + 0.1));
                case DimensionKind.Height:
                    return (new double2(_origin.x, _origin.y), new double2(_origin.x, top));
                case DimensionKind.Spring:
                    return (new double2(left + 0.02, _origin.y), new double2(left + 0.02, SpringY));
                case DimensionKind.Rise:
                    return (new double2(_origin.x, SpringY), new double2(_origin.x, top));
                default:
                    // HTML: i + rmin/100 a i + rmax/100, com rmin = 0,35·rW e rmax = 1,25·rW.
                    return (new double2(left + 0.35 * _widthCm / 100, SpringY), new double2(left + 1.25 * _widthCm / 100, SpringY));
            }
        }
    }
}
