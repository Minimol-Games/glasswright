using System.Collections.Generic;
using Glasswright.Core.Windows;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C09, C01 · onde cai cada traço do croqui da ficha (e do desenho da encomenda): o contorno da janela, a corda da
    /// nascente e as linhas de cota, em px do canvas (620 de largura na ficha). HTML: GWcroqui e GWcotasDraw.
    /// </summary>
    public sealed class DimensionSketch
    {
        public const double CanvasWidth = 620;

        private readonly WindowShape _shape;
        private readonly double _scale, _columnX;

        public DimensionSketch(WindowShape shape, IReadOnlyList<double2> silhouette)
        {
            _shape = shape;
            Unit = CanvasWidth / 26;
            var u = Unit;
            // HTML: bx0 = 2u, by0 = 1,6u; sobra 5,2u à direita e 4,6u embaixo para as cotas.
            var roomW = CanvasWidth - 2 * u - 5.2 * u;
            var roomH = CanvasHeight - 1.6 * u - 4.6 * u;
            _scale = math.min(roomW / shape.Width, roomH / shape.Height);
            var w = shape.Width * _scale;
            var h = shape.Height * _scale;
            Window = new double4(2 * u + (roomW - w) / 2, 1.6 * u + (roomH - h) / 2, w, h);
            _columnX = Window.x + w + 1.3 * u;
            Outline = Trace(silhouette);
        }

        /// <summary>O mesmo desenho com a janela num lugar e numa escala dados (HTML: O0 chama GWcotasDraw direto).</summary>
        public DimensionSketch(WindowShape shape, IReadOnlyList<double2> silhouette, double2 at, double scale, double unit)
        {
            _shape = shape;
            Unit = unit;
            _scale = scale;
            Window = new double4(at, shape.Width * scale, shape.Height * scale);
            _columnX = Window.x + Window.z + 1.3 * unit;
            Outline = Trace(silhouette);
        }

        /// <summary>A unidade das medidas do desenho (HTML: u = W/26).</summary>
        public double Unit { get; }

        /// <summary>Tem arco: o canvas é mais alto e a nascente aparece (HTML: g.arc).</summary>
        public bool Arched => _shape.SpringY > 0;

        /// <summary>HTML: height = g.arc ? 600 : 440.</summary>
        public double CanvasHeight => Arched ? 600 : 440;

        /// <summary>A janela no canvas: x, y, largura, altura.</summary>
        public double4 Window { get; }

        public double2[] Outline { get; }

        /// <summary>A altura da nascente, ou a base da janela sem arco (HTML: ySp).</summary>
        public double SpringY => Arched ? Window.y + _shape.SpringY * _scale : Window.y + Window.w;

        /// <summary>Até onde vai a corda tracejada da nascente, passando da coluna das cotas.</summary>
        public double SpringEndX => _columnX + 0.4 * Unit;

        /// <summary>A linha de uma cota.</summary>
        /// <param name="d">A cota.</param>
        /// <param name="known">Já medida: o raio vai até a ponta seca; sem medir, até o meio da corda.</param>
        public SketchLine Line(WindowDimension d, bool known)
        {
            double left = Window.x, right = left + Window.z, top = Window.y, bottom = top + Window.w;
            switch (d.Kind)
            {
                case DimensionKind.Width:
                    var y = bottom + 1.2 * Unit;
                    return new SketchLine(d.Kind, new double2(left, y), new double2(right, y));
                case DimensionKind.Height:
                    return new SketchLine(d.Kind, new double2(_columnX, top), new double2(_columnX, bottom));
                case DimensionKind.Spring:
                    return new SketchLine(d.Kind, new double2(_columnX, bottom), new double2(_columnX, SpringY));
                case DimensionKind.Rise:
                    return new SketchLine(d.Kind, new double2(_columnX, SpringY), new double2(_columnX, top));
                default:
                    var ry = SpringY + 1.1 * Unit;
                    var end = known ? left + d.Real / 0.15 * _scale : left + Window.z * 0.5;
                    return new SketchLine(d.Kind, new double2(left, ry), new double2(end, ry));
            }
        }

        private double2[] Trace(IReadOnlyList<double2> silhouette)
        {
            if (silhouette == null || silhouette.Count < 3)
                silhouette = new[]
                {
                    new double2(0, 0), new double2(_shape.Width, 0),
                    new double2(_shape.Width, _shape.Height), new double2(0, _shape.Height),
                };
            var outline = new double2[silhouette.Count];
            for (var i = 0; i < outline.Length; i++) outline[i] = Window.xy + silhouette[i] * _scale;
            return outline;
        }
    }
}
