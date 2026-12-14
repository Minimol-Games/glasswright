using Glasswright.Core.Bench.Table;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D07 · o que a interface mostra por cima do polimento: o polimento na mesa (para o botão de pular e a dica), o
    /// último que terminou (para o selo, que fica depois de o pó sair), se o ponteiro está sobre o pó (para o cursor de
    /// pano) e a conversão da tela lógica para os pixels da janela. Implementado pela camada do pó da bancada; a view
    /// da UI o recebe no Inspector.
    /// </summary>
    public interface IPolishOverlay
    {
        /// <summary>O polimento na mesa; null sem polimento ou depois de o pó sair.</summary>
        TablePolish Polish { get; }

        /// <summary>O último polimento mostrado, mesmo depois de sair (o selo dura mais que o pó).</summary>
        TablePolish LastPolish { get; }

        /// <summary>O pixel da janela (y para cima) está sobre o pó do polimento na mesa.</summary>
        bool IsOverDust(Vector2 screenPixel);

        /// <summary>Do ponto da tela lógica (1920 × 1080, y para baixo) ao pixel da janela (y para cima).</summary>
        Vector2 LogicalToScreenPixel(double2 logical);
    }
}
