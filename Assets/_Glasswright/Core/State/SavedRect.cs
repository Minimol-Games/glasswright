namespace Glasswright.Core.State
{
    /// <summary>Um retângulo da mesa guardado no save (HTML: { x, y, w, h }).</summary>
    public sealed class SavedRect
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
    }
}
