using System.Collections.Generic;
using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D08 · o que a mesa desenha da seleção, em px lógicos da tela de 1920 × 1080 com y para baixo (HTML: o desenho do
    /// canvas com G, t2 e selecao): a caixa de cada peça selecionada, o retângulo do Shift + arrastar e o laço.
    /// </summary>
    public sealed class SelectionMarks
    {
        /// <summary>A caixa de cada peça selecionada (HTML: caixaPeca).</summary>
        public readonly List<Rect> Boxes = new List<Rect>();

        /// <summary>
        /// D08 · a caixa das peças do grupo em prévia no diálogo "Sugerir montes", contornadas em dourado (HTML: b, o
        /// strokeRect rgba(230,178,76,.95) de 3 px).
        /// </summary>
        public readonly List<Rect> Hints = new List<Rect>();

        /// <summary>Os pontos do laço em curso (HTML: t2).</summary>
        public readonly List<Vector2> Lasso = new List<Vector2>();

        /// <summary>O retângulo em curso (HTML: G), ou null.</summary>
        public Rect? Marquee;

        /// <summary>Quantas peças a seleção tem (a barra diz "N peças").</summary>
        public int Count;

        /// <summary>A barra da seleção está à vista (HTML: as, 2 ou mais peças e nada em curso).</summary>
        public bool ShowBar;

        public void Clear()
        {
            Boxes.Clear();
            Hints.Clear();
            Lasso.Clear();
            Marquee = null;
            Count = 0;
            ShowBar = false;
        }
    }
}
