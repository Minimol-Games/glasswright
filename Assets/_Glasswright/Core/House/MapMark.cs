namespace Glasswright.Core.House
{
    /// <summary>
    /// Uma marca do desenho do mapa, em pixels do canvas 1500×920: retângulo (x, y, largura, altura) e um valor (a
    /// opacidade da mancha ou o índice da cor do telhado). Ponto (árvore) usa só x e y.
    /// </summary>
    public readonly struct MapMark
    {
        public MapMark(double x, double y, double width, double height, double value)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Value = value;
        }

        public double X { get; }
        public double Y { get; }
        public double Width { get; }
        public double Height { get; }
        public double Value { get; }
    }
}
