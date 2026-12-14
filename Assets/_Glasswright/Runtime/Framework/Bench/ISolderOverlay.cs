using System.Collections.Generic;
using Glasswright.Core.Bench.Table;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D06 · o que a interface mostra por cima da solda: os rótulos de texto do último quadro (em px da mesa), a solda
    /// (para o selo do fim) e as conversões da mesa e da tela lógica para os pixels da janela. Implementado pela
    /// camada da solda da bancada; a view da UI o recebe no Inspector.
    /// </summary>
    public interface ISolderOverlay
    {
        /// <summary>Os rótulos de texto do último quadro; vazio sem solda.</summary>
        IReadOnlyList<SolderLabel> Labels { get; }

        /// <summary>A solda na mesa; null sem solda.</summary>
        TableSolder Solder { get; }

        /// <summary>Movimento reduzido (HTML: R.movReduzido): o selo fica menos tempo.</summary>
        bool ReducedMotion { get; }

        /// <summary>Do ponto da mesa (px, y para baixo) ao pixel da janela (y para cima), pela câmera da mesa.</summary>
        Vector2 TableToScreenPixel(double2 table);

        /// <summary>Do ponto da tela lógica (1920 × 1080, y para baixo) ao pixel da janela (y para cima).</summary>
        Vector2 LogicalToScreenPixel(double2 logical);
    }
}
