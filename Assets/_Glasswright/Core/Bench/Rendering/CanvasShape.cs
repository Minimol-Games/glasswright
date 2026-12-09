using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D06 · uma forma desenhada no canvas da mesa, em px da mesa: o caminho (arco, elipse, segmento, retângulo de cantos
    /// redondos ou linha quebrada), preenchido ou
    /// traçado, com a tinta, o globalAlpha e a mistura (source-over ou lighter). É o que o HTML faz com beginPath, o
    /// caminho e um fill ou stroke.
    /// </summary>
    public readonly struct CanvasShape
    {
        private CanvasShape(CanvasShapeKind kind, double2 center, double2 radii, double rotation, double2 angles,
            double2 end, bool stroke, double lineWidth, CanvasPaint paint, double alpha, bool lighter,
            double cornerRadius = 0, int pointStart = 0, int pointCount = 0, bool closed = false)
        {
            CornerRadius = cornerRadius;
            PointStart = pointStart;
            PointCount = pointCount;
            Closed = closed;
            Kind = kind;
            Center = center;
            Radii = radii;
            Rotation = rotation;
            Angles = angles;
            End = end;
            Stroke = stroke;
            LineWidth = lineWidth;
            Paint = paint;
            Alpha = alpha;
            Lighter = lighter;
        }

        /// <summary>Arco de círculo (HTML: arc(x, y, r, a0, a1)); sem <paramref name="width"/>, preenchido.</summary>
        public static CanvasShape Arc(double2 center, double radius, double a0, double a1, CanvasPaint paint,
            double alpha, double width = 0, bool lighter = false) =>
            new CanvasShape(CanvasShapeKind.Arc, center, new double2(radius, radius), 0, new double2(a0, a1), default,
                width > 0, width, paint, alpha, lighter);

        /// <summary>Elipse (HTML: ellipse(x, y, rx, ry, rot, a0, a1)); sem <paramref name="width"/>, preenchida.</summary>
        public static CanvasShape Ellipse(double2 center, double2 radii, double rotation, double a0, double a1,
            CanvasPaint paint, double alpha, double width = 0) =>
            new CanvasShape(CanvasShapeKind.Ellipse, center, radii, rotation, new double2(a0, a1), default, width > 0,
                width, paint, alpha, false);

        /// <summary>Segmento traçado (HTML: moveTo, lineTo, stroke), com a ponta reta (lineCap butt).</summary>
        public static CanvasShape Line(double2 from, double2 to, CanvasPaint paint, double alpha, double width) =>
            new CanvasShape(CanvasShapeKind.Line, from, default, 0, default, to, true, width, paint, alpha, false);

        /// <summary>
        /// Retângulo de cantos redondos com o centro, a meia largura e a meia altura, o raio do canto e a rotação em
        /// volta do centro (HTML: roundRect dentro de translate e rotate); sem <paramref name="width"/>, preenchido.
        /// </summary>
        public static CanvasShape RoundRect(double2 center, double2 halfSize, double cornerRadius, double rotation,
            CanvasPaint paint, double alpha, double width = 0) =>
            new CanvasShape(CanvasShapeKind.RoundRect, center, halfSize, rotation, default, default, width > 0, width,
                paint, alpha, false, cornerRadius);

        /// <summary>
        /// Linha quebrada pelos <paramref name="count"/> pontos da lista de pontos a partir de <paramref name="start"/>
        /// (HTML: moveTo, lineTo…, closePath com <paramref name="closed"/>); sem <paramref name="width"/>, preenchida.
        /// </summary>
        public static CanvasShape Path(int start, int count, bool closed, CanvasPaint paint, double alpha,
            double width = 0) =>
            new CanvasShape(CanvasShapeKind.Path, default, default, 0, default, default, width > 0, width, paint, alpha,
                false, 0, start, count, closed);

        /// <summary>
        /// A rede acesa da solda, em screen, recortada pelo círculo de <paramref name="center"/> e
        /// <paramref name="radius"/> (HTML: globalCompositeOperation = "screen", arc, clip, drawImage).
        /// </summary>
        public static CanvasShape NetworkLight(double2 center, double radius, double alpha) =>
            new CanvasShape(CanvasShapeKind.NetworkLight, center, new double2(radius, radius), 0, default, default,
                false, 0, default, alpha, false);

        public CanvasShapeKind Kind { get; }

        /// <summary>O raio dos cantos do retângulo.</summary>
        public double CornerRadius { get; }

        /// <summary>O primeiro ponto da linha quebrada na lista de pontos.</summary>
        public int PointStart { get; }

        /// <summary>Quantos pontos a linha quebrada tem.</summary>
        public int PointCount { get; }

        /// <summary>A linha quebrada volta ao primeiro ponto (HTML: closePath).</summary>
        public bool Closed { get; }

        /// <summary>O centro (arco, elipse, retângulo) ou o começo (segmento).</summary>
        public double2 Center { get; }

        /// <summary>Os raios; no arco, os dois iguais; no retângulo, a meia largura e a meia altura.</summary>
        public double2 Radii { get; }

        public double Rotation { get; }

        /// <summary>O ângulo de começo e o de fim, em radianos, no sentido horário da tela.</summary>
        public double2 Angles { get; }

        /// <summary>O fim do segmento.</summary>
        public double2 End { get; }

        /// <summary>Traçado (stroke); senão, preenchido (fill).</summary>
        public bool Stroke { get; }

        public double LineWidth { get; }

        public CanvasPaint Paint { get; }

        /// <summary>O globalAlpha do canvas.</summary>
        public double Alpha { get; }

        /// <summary>Mistura aditiva (HTML: globalCompositeOperation = "lighter").</summary>
        public bool Lighter { get; }

        public override string ToString() =>
            $"{(Stroke ? "s" : "f")} {Kind} {Center.x:0.##},{Center.y:0.##} r{Radii.x:0.##} a{Alpha:0.###}";
    }
}
