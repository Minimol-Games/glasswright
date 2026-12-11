using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D08 · o desenho de uma peça para a grade do monte aberto (HTML: z5 com o cv da peça): o sprite numa folha
    /// sRGB, o tamanho da caixa dele em px da mesa, e o giro e o verso da peça.
    /// </summary>
    public readonly struct PieceThumb
    {
        public PieceThumb(Texture texture, Rect uv, Vector2 size, int rotation, bool back)
        {
            Texture = texture;
            Uv = uv;
            Size = size;
            Rotation = rotation;
            Back = back;
        }

        /// <summary>A folha dos sprites, bytes sRGB com alfa reto; null enquanto a arte não existe.</summary>
        public Texture Texture { get; }

        /// <summary>O sprite na folha, de 0 a 1 (y para cima, como o UI Toolkit lê).</summary>
        public Rect Uv { get; }

        /// <summary>O tamanho do sprite em px da mesa (HTML: bb.w · s, bb.h · s).</summary>
        public Vector2 Size { get; }

        /// <summary>Quartos de volta (HTML: rot).</summary>
        public int Rotation { get; }

        /// <summary>A peça está virada: o desenho espelha (HTML: verso).</summary>
        public bool Back { get; }
    }
}
