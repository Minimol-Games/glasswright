using Glasswright.Core.Bench.Geometry;
using Glasswright.Core.Bench.Rendering;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D10 · de onde sai o fantasma da mão-guia (HTML: M7.desenhar, o cv.lit da peça): numa peça de vidro, a arte acesa
    /// das peças no lugar com os triângulos da peça (o px da fonte é o px do desenho vezes <see cref="K"/>, como as
    /// peças soltas); numa tira de chumbo, o canvas da tira na folha (<see cref="Slot"/>) esticado na caixa da tira.
    /// <see cref="Center"/> é o centro da peça no desenho. Sem <see cref="Texture"/> a arte ainda não existe.
    /// </summary>
    public readonly struct GuideGhostArt
    {
        public GuideGhostArt(Texture texture, bool lead, TriangleMesh mesh, double2 center, double k, double4 slot,
            PieceSpriteLayout layout)
        {
            Texture = texture;
            Lead = lead;
            Mesh = mesh;
            Center = center;
            K = k;
            Slot = slot;
            Layout = layout;
        }

        /// <summary>A arte acesa das peças, ou a folha das tiras de chumbo (bytes sRGB, alfa reto, y para baixo).</summary>
        public Texture Texture { get; }

        public bool Lead { get; }

        /// <summary>Os triângulos da peça de vidro, em px do desenho; null na tira de chumbo.</summary>
        public TriangleMesh Mesh { get; }

        public double2 Center { get; }

        /// <summary>A escala da arte acesa (px da fonte por px do desenho).</summary>
        public double K { get; }

        /// <summary>O canvas da tira na folha: x, y, largura e altura em px.</summary>
        public double4 Slot { get; }

        /// <summary>A caixa da tira de chumbo no desenho (para <c>TableGuideHand.Ghost</c>).</summary>
        public PieceSpriteLayout Layout { get; }

        public bool IsValid => Texture != null;
    }
}
