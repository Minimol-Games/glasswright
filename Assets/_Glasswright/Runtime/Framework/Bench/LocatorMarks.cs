using System.Collections.Generic;
using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D08 · o que o localizador e o brilho da última peça desenham na mesa, em px do canvas lógico de 1920 × 1080
    /// (y para baixo), com a câmera já aplicada (HTML: _desenharLocalizador e o brilho de ultimaPeca, antes dos
    /// tapetes). A mesa preenche e a camada dos tapetes desenha; reaproveitado a cada quadro.
    /// </summary>
    public sealed class LocatorMarks
    {
        /// <summary>A região dos passos 1 e 2 (o quadrante ou o nono do tabuleiro).</summary>
        public bool HasRegion;

        public Rect Region;
        public float RegionRadius, RegionWidth;
        public Color RegionFill, RegionStroke;

        /// <summary>O contorno do alvo no passo 3: as linhas (fechadas no vidro, abertas na tira de chumbo).</summary>
        public readonly List<Vector2[]> Outline = new List<Vector2[]>();

        public bool OutlineClosed;

        /// <summary>As passadas do contorno, da mais larga e fraca à fina e forte (HTML: d6).</summary>
        public readonly List<(float Width, Color Color)> OutlineLayers = new List<(float, Color)>();

        /// <summary>O brilho da última peça: um círculo em volta dela.</summary>
        public bool HasLast;

        public Vector2 LastCenter;
        public float LastRadius, LastWidth;
        public Color LastFill, LastStroke;

        private readonly List<GlowOutline> _pool = new List<GlowOutline>();

        /// <summary>D04 · os contornos dos efeitos do encaixe (HTML: fx pisca e encaixe).</summary>
        public readonly List<GlowOutline> Glows = new List<GlowOutline>();

        /// <summary>Há algo a desenhar.</summary>
        public bool Any => HasRegion || Outline.Count > 0 || HasLast || Glows.Count > 0;

        /// <summary>D04 · um contorno novo (do conjunto reaproveitado), já na lista.</summary>
        public GlowOutline AddGlow()
        {
            if (_pool.Count <= Glows.Count) _pool.Add(new GlowOutline());
            var g = _pool[Glows.Count];
            g.Clear();
            Glows.Add(g);
            return g;
        }

        public void Clear()
        {
            Glows.Clear();
            HasRegion = false;
            Outline.Clear();
            OutlineLayers.Clear();
            HasLast = false;
        }
    }
}
