using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Windows
{
    /// <summary>
    /// C09 · as cotas que cada forma de janela pede, na ordem de medir (HTML: NV.cotas): retângulo e redondos, largura e
    /// altura; meia-lua, corda e flecha; arco, largura, nascente e flecha; ogiva, mais o raio.
    /// </summary>
    public static class WindowDimensions
    {
        public static IReadOnlyList<WindowDimension> Of(WindowShape shape)
        {
            var size = WindowSize.Of(shape);
            var width = new WindowDimension(DimensionKind.Width, MeasuringTool.Tape, size.Width);
            if (shape.Shape == "meia_lua")
                return new[] { width, new WindowDimension(DimensionKind.Rise, MeasuringTool.FoldingRule, size.Height) };
            if (shape.SpringY <= 0)
                return new[] { width, new WindowDimension(DimensionKind.Height, MeasuringTool.Tape, size.Height) };

            var rise = JsRound(shape.SpringY * 0.15);
            var list = new List<WindowDimension>
            {
                width,
                new WindowDimension(DimensionKind.Spring, MeasuringTool.Tape, size.Height - rise),
                new WindowDimension(DimensionKind.Rise, MeasuringTool.FoldingRule, rise),
            };
            if (shape.Shape == "lanceta")
            {
                // HTML: ((W/2)² + ys²) / W · 0,15.
                var half = shape.Width / 2.0;
                list.Add(new WindowDimension(DimensionKind.Radius, MeasuringTool.BeamCompass,
                    JsRound((half * half + shape.SpringY * shape.SpringY) / shape.Width * 0.15)));
            }
            return list;
        }

        private static int JsRound(double x) => (int)math.floor(x + 0.5);
    }
}
