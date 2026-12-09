namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>D06 · o caminho de uma forma do canvas (HTML: arc, ellipse, moveTo + lineTo, roundRect).</summary>
    public enum CanvasShapeKind
    {
        /// <summary>Arco de círculo de <c>Angles.x</c> a <c>Angles.y</c> (HTML: arc); 0 a 7 é o círculo inteiro.</summary>
        Arc,

        /// <summary>Arco de elipse girada (HTML: ellipse).</summary>
        Ellipse,

        /// <summary>Segmento de <c>Center</c> a <c>End</c> (HTML: moveTo + lineTo).</summary>
        Line,

        /// <summary>
        /// Retângulo de cantos redondos girado: centro, meia largura e meia altura em <c>Radii</c>, raio do canto em
        /// <c>CornerRadius</c> (HTML: roundRect, com translate e rotate).
        /// </summary>
        RoundRect,

        /// <summary>
        /// Linha quebrada pelos pontos <c>PointStart</c> a <c>PointStart + PointCount − 1</c> da lista de pontos,
        /// fechada ou não (HTML: moveTo, lineTo…, closePath).
        /// </summary>
        Path,
    }
}
