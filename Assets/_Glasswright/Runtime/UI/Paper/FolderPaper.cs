using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// O papel da pasta da galeria (HTML: #palco .t07, a luz linear-gradient(rgba(255,240,205,.5), transparent 40%) sobre
    /// radial-gradient(ellipse at 50% 20%, #efe0bd, #d9c392 85%)), sem o grão.
    /// </summary>
    internal static class FolderPaper
    {
        private static readonly Color Middle = new Color32(0xEF, 0xE0, 0xBD, 255), Rim = new Color32(0xD9, 0xC3, 0x92, 255),
            Cream = new Color32(255, 240, 205, 255);

        private const float RimStop = 0.85f, CreamAlpha = 0.5f, CreamReach = 0.4f;
        private const int Columns = 32, Rows = 30;

        /// <summary>A cor num ponto: a elipse vai até o canto mais longe, √2 vezes o lado mais longe.</summary>
        internal static Color At(Vector2 point, Vector2 size)
        {
            var x = (point.x / size.x - 0.5f) / (0.5f * Mathf.Sqrt(2));
            var y = (point.y / size.y - 0.2f) / (0.8f * Mathf.Sqrt(2));
            var paper = Color.Lerp(Middle, Rim, Mathf.Sqrt(x * x + y * y) / RimStop);
            return Color.Lerp(paper, Cream, CreamAlpha * (1 - Mathf.Clamp01(point.y / size.y / CreamReach)));
        }

        internal static void Draw(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!(size.x > 0) || !(size.y > 0)) return;
            PaperGrid.Fill(ctx, size, Columns, Rows, 0, p => At(p, size));
        }
    }
}
