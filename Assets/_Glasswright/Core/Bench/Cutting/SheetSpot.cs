namespace Glasswright.Core.Bench.Cutting
{
    /// <summary>
    /// D02 · onde um molde fica na folha da mesa de corte, em px a partir do canto da folha (HTML: emp.itens, {q, x, y,
    /// w, h}).
    /// </summary>
    public readonly struct SheetSpot
    {
        public SheetSpot(CutPattern pattern, double x, double y, double width, double height)
        {
            Pattern = pattern;
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public CutPattern Pattern { get; }
        public double X { get; }
        public double Y { get; }
        public double Width { get; }
        public double Height { get; }
    }
}
