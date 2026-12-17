using Glasswright.Core.Bench.Table;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D10 · os textos do tutorial por cima da mesa no montar: o objetivo, a barra de dicas, os textos que flutuam (os
    /// marcos e o "Isso.") e a pose da mão do gesto (para a pílula do girar), com a rotação ligada, o movimento reduzido e
    /// as conversões para os pixels da janela. Implementado pelo dono da mesa; a view da UI o recebe no Inspector.
    /// </summary>
    public interface IBenchTutorial
    {
        /// <summary>O objetivo do tutorial da montagem; null sem mesa.</summary>
        TableObjective Objective { get; }

        /// <summary>A barra de dicas do montar; null sem mesa.</summary>
        TableHintBar Hints { get; }

        /// <summary>Os textos que flutuam na mesa; null sem mesa.</summary>
        TableMarks Marks { get; }

        /// <summary>A pose da mão do gesto no último quadro (o rótulo do girar); sem rótulo, Label é false.</summary>
        GestureHandPose GesturePose { get; }

        /// <summary>A rotação das peças está ligada (HTML: mesa.rotacao): a barra do gamepad tem o girar.</summary>
        bool Rotation { get; }

        /// <summary>Movimento reduzido (HTML: R.movReduzido): as chaves de opacidade do ftx-fade.</summary>
        bool ReducedMotion { get; }

        /// <summary>Do ponto da mesa (px, y para baixo) ao pixel da janela (y para cima), pela câmera da mesa.</summary>
        Vector2 TableToScreenPixel(double2 table);

        /// <summary>Do ponto da tela lógica (1920 × 1080, y para baixo) ao pixel da janela (y para cima).</summary>
        Vector2 LogicalToScreenPixel(double2 logical);

        /// <summary>Do ponto da mesa (px) ao ponto da tela lógica (1920 × 1080).</summary>
        double2 TableToLogical(double2 table);
    }
}
