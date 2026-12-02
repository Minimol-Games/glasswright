using System.Collections.Generic;
using UnityEngine;

namespace Glasswright.Framework.Picking
{
    /// <summary>
    /// A06 · foco pelas setas/direcional: escolhe o alvo seguinte na direção pedida, dentro de um cone, pesando o desvio
    /// lateral em dobro; sem ninguém no cone, anda na lista (direita/baixo avança, esquerda/cima volta).
    /// Posições em coordenadas normalizadas da tela (−1…1, y para cima), como o HTML. HTML: Z2 (app.js L2617).
    /// </summary>
    public static class FocusNavigator
    {
        /// <summary>Avanço mínimo na direção para contar (u &lt; 0,01 é ignorado).</summary>
        public const float MinForward = 0.01f;

        /// <summary>Desvio lateral máximo em relação ao avanço (d &gt; u·2,5 fica fora do cone).</summary>
        public const float ConeRatio = 2.5f;

        /// <summary>
        /// Índice do próximo alvo, ou -1 se a lista está vazia. Sem foco (<paramref name="current"/> &lt; 0), o primeiro.
        /// </summary>
        public static int Next(IReadOnlyList<Vector2> positions, int current, Vector2 direction)
        {
            if (positions.Count == 0) return -1;
            if (current < 0 || current >= positions.Count) return 0;

            var from = positions[current];
            var best = -1;
            var bestScore = float.MaxValue;
            for (var i = 0; i < positions.Count; i++)
            {
                if (i == current) continue;
                var h = positions[i].x - from.x;
                var f = positions[i].y - from.y;
                var u = h * direction.x + f * direction.y;
                var d = Mathf.Abs(h * direction.y - f * direction.x);
                if (u < MinForward || d > u * ConeRatio) continue;
                var score = u + d * 2;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }
            if (best >= 0) return best;

            var step = direction.x - direction.y > 0 ? 1 : -1;
            return (current + step + positions.Count) % positions.Count;
        }
    }
}
