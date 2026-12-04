using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · onde cada sprite fica numa folha (textura única com vários sprites lado a lado). O HTML usa um canvas por
    /// sprite; a folha é do porte. Prateleiras da esquerda para a direita, na ordem dos sprites: quando o próximo passa
    /// da largura, começa uma prateleira nova embaixo da mais alta. Posições em px inteiros, com folga entre sprites.
    /// </summary>
    public sealed class PieceSpriteSheet
    {
        private PieceSpriteSheet(IReadOnlyList<int2> slots, int2 size)
        {
            Slots = slots;
            Size = size;
        }

        /// <summary>Canto de cima à esquerda de cada sprite, na ordem.</summary>
        public IReadOnlyList<int2> Slots { get; }

        /// <summary>Largura e altura usadas da folha.</summary>
        public int2 Size { get; }

        public static PieceSpriteSheet Pack(IReadOnlyList<int2> sizes, int maxWidth, int gap)
        {
            var slots = new int2[sizes.Count];
            int x = 0, y = 0, rowHeight = 0, width = 0;
            for (var i = 0; i < sizes.Count; i++)
            {
                var s = sizes[i];
                if (x > 0 && x + s.x > maxWidth)
                {
                    y += rowHeight + gap;
                    x = 0;
                    rowHeight = 0;
                }
                slots[i] = new int2(x, y);
                x += s.x + gap;
                rowHeight = math.max(rowHeight, s.y);
                width = math.max(width, x - gap);
            }
            return new PieceSpriteSheet(slots, new int2(width, y + rowHeight));
        }
    }
}
