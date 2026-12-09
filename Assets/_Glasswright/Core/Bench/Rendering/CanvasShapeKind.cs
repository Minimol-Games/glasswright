namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>D06 · o caminho de uma forma do canvas (HTML: arc, ellipse, moveTo + lineTo).</summary>
    public enum CanvasShapeKind
    {
        /// <summary>Arco de círculo de <c>Angles.x</c> a <c>Angles.y</c> (HTML: arc); 0 a 7 é o círculo inteiro.</summary>
        Arc,

        /// <summary>Arco de elipse girada (HTML: ellipse).</summary>
        Ellipse,

        /// <summary>Segmento de <c>Center</c> a <c>End</c> (HTML: moveTo + lineTo).</summary>
        Line,
    }
}
