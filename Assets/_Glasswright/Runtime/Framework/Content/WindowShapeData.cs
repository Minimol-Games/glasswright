using System;

namespace Glasswright.Framework.Content
{
    /// <summary>A forma do vão de um vitral (Z2: W, H, forma e a nascente tirada da silhueta, NV.geo).</summary>
    [Serializable]
    public struct WindowShapeData
    {
        public string StainedGlass;
        public int Width;
        public int Height;
        public string Shape;
        public double SpringY;
    }
}
