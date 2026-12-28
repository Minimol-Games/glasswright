using System.Collections.Generic;
using Glasswright.Core.Windows;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C01 · onde ficam o vitral, as cotas e a figura de 1,70 m no desenho da encomenda, em px do canvas de 380 × 500.
    /// HTML: O0.
    /// </summary>
    public sealed class OrderDrawingSketch
    {
        public const double Width = 380, Height = 500;

        private const double PersonCentimeters = 170;

        public OrderDrawingSketch(WindowShape shape)
        {
            var scale = math.min(Width * 0.7 / shape.Width, Height * 0.64 / shape.Height);
            double w = shape.Width * scale, h = shape.Height * scale;
            var at = new double2((Width - w) / 2, Height * 0.09 + (Height * 0.68 - h) / 2);
            Lines = new DimensionSketch(shape, null, at, scale, Height * 0.032);
            Dimensions = WindowDimensions.Of(shape);
            var size = WindowSize.Of(shape);
            FigureX = at.x - Width * 0.07;
            FigureBase = at.y + h;
            // HTML: a figura não passa do título, e não há figura nos redondos.
            if (!size.Round && size.Height > 0)
                FigureHeight = math.min(PersonCentimeters * h / size.Height, FigureBase - Height * 0.2);
        }

        /// <summary>O lugar do vitral e as linhas de cota (HTML: GWcotasDraw com u = 0,032 da altura).</summary>
        public DimensionSketch Lines { get; }

        public IReadOnlyList<WindowDimension> Dimensions { get; }

        /// <summary>O meio da figura.</summary>
        public double FigureX { get; }

        /// <summary>O chão da figura, na base da janela.</summary>
        public double FigureBase { get; }

        /// <summary>A altura da figura de 1,70 m; 0 nas janelas redondas.</summary>
        public double FigureHeight { get; }
    }
}
