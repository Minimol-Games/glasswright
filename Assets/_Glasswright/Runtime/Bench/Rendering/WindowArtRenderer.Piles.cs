using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Glasswright.Bench.Rendering
{
    public sealed partial class WindowArtRenderer
    {
        /// <summary>
        /// D08 · onde está o relevo da peça de vidro <paramref name="i"/> na folha de <paramref name="art"/>: x, y,
        /// largura e altura em px da folha, só a caixa da peça (sem a margem do efeito) (HTML: o cv da peça, z5).
        /// </summary>
        public static double4 ReliefRect(LoosePieceArt art, StainedGlass glass, CutPiece piece, int i)
        {
            var sprite = PieceSpriteLayout.For(glass, piece, art.Quality);
            var e = PieceEffectLayout.For(PieceEffect.Relief, sprite.PixelWidth, sprite.PixelHeight, art.Quality,
                PieceEffectLayout.ReliefScale(sprite, PieceSpriteLayout.BoardScale(glass)));
            var slot = art.ReliefSheet.Slots[i];
            return new double4(slot.x + e.Draw.x, slot.y + e.Draw.y, e.Draw.z, e.Draw.w);
        }

        /// <summary>
        /// D08 · cópia de uma folha de sprites para a UI: os bytes sRGB do canvas passam como estão, e a textura sRGB
        /// os devolve como cor linear (como o cartão da referência). Quem chama é dono da textura.
        /// </summary>
        public static RenderTexture SrgbCopy(RenderTexture source, string name)
        {
            var copy = new RenderTexture(source.width, source.height, GraphicsFormat.R8G8B8A8_SRGB, GraphicsFormat.None)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            copy.Create();
            Graphics.CopyTexture(source, 0, 0, copy, 0, 0);
            return copy;
        }
    }
}
