using System.Collections.Generic;
using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D08 · os tapetes de feltro dos montes, desenhados numa camada do tamanho do canvas que a mesa põe por baixo das
    /// peças soltas (HTML: _desenharTapetes, antes das soltas). Implementado pela UI.
    /// </summary>
    public interface IBenchMats
    {
        /// <summary>A camada desenhada, ou null sem tapetes nem localizador.</summary>
        Texture Layer { get; }

        /// <summary>
        /// Desenha os tapetes com <paramref name="pixelRatio"/> px por px do canvas; vazio apaga a camada. Os nomes nas
        /// abas vêm dos montes de <paramref name="piles"/> (HTML: nomeMonte).
        /// </summary>
        void ShowMats(IReadOnlyList<MatView> mats, PilesPanel piles, float pixelRatio);

        /// <summary>
        /// D08 · o localizador e o brilho da última peça, desenhados na mesma camada, por baixo dos tapetes (HTML:
        /// _desenharLocalizador e ultimaPeca, logo antes de _desenharTapetes); vazio apaga.
        /// </summary>
        void ShowLocator(LocatorMarks marks, float pixelRatio);

        /// <summary>A largura do nome na aba do monte, em px de tela, ou 0 se ainda não foi medida (HTML: _largAlca).</summary>
        float LabelWidth(string pileId);
    }
}
