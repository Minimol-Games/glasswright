using System.Collections.Generic;
using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D04 · um contorno brilhante do alvo de uma peça, em px do canvas lógico (HTML: d6 sobre o pathAlvo, com o
    /// preenchimento opcional do clarão). Reaproveitado a cada quadro.
    /// </summary>
    public sealed class GlowOutline
    {
        /// <summary>As linhas do alvo (fechadas no vidro, abertas na tira de chumbo).</summary>
        public readonly List<Vector2[]> Lines = new List<Vector2[]>();

        /// <summary>As passadas, da mais larga e fraca à fina e forte (HTML: d6).</summary>
        public readonly List<(float Width, Color Color)> Layers = new List<(float, Color)>();

        public bool Closed;

        /// <summary>O preenchimento do alvo antes das passadas, ou alfa 0 (HTML: _desenharPisca, fill).</summary>
        public Color Fill;

        /// <summary>Desenhado depois do localizador (HTML: o encaixe vem por cima de tudo, em _desenharFx).</summary>
        public bool Late;

        public void Clear()
        {
            Lines.Clear();
            Layers.Clear();
            Closed = false;
            Fill = default;
            Late = false;
        }
    }
}
