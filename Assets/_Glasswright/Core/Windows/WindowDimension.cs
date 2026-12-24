namespace Glasswright.Core.Windows
{
    /// <summary>Uma cota do vão, com o instrumento e o valor real em cm (HTML: NV.cotas, { k, inst, real }).</summary>
    public readonly struct WindowDimension
    {
        public WindowDimension(DimensionKind kind, MeasuringTool tool, int real)
        {
            Kind = kind;
            Tool = tool;
            Real = real;
        }

        public DimensionKind Kind { get; }
        public MeasuringTool Tool { get; }

        /// <summary>A medida certa, em cm.</summary>
        public int Real { get; }
    }
}
