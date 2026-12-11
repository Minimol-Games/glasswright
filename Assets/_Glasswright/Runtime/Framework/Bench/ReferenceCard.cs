using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D08 · o que a barra mostra da referência no canto da mesa (HTML: gwRC e .t06-ref): a legenda com a tecla, a
    /// moldura tracejada do cartão fechado e o cartão com o desenho do vitral.
    /// </summary>
    public sealed class ReferenceCard
    {
        /// <summary>A legenda do canto ("ver o desenho" / "esconder o desenho") aparece (HTML: gwRCr, on).</summary>
        public bool Corner { get; set; }

        /// <summary>A moldura tracejada com "desenho" aparece: o cartão está fechado (HTML: data-estado "fechada").</summary>
        public bool Frame { get; set; }

        /// <summary>A referência está à vista: a legenda diz "esconder" (HTML: E).</summary>
        public bool Shown { get; set; }

        /// <summary>O cartão com o desenho aparece (HTML: C5, x4.hidden).</summary>
        public bool Card { get; set; }

        /// <summary>O desenho do vitral, bytes sRGB com alfa reto (HTML: j1).</summary>
        public Texture Art { get; set; }

        /// <summary>Onde fica o desenho no canvas do cartão, em px lógicos (HTML: C5).</summary>
        public Rect ArtRect { get; set; }
    }
}
