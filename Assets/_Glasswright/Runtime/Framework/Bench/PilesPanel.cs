using System;
using System.Collections.Generic;

namespace Glasswright.Framework.Bench
{
    /// <summary>D08 · o que o trilho de montes mostra (HTML: dr, montar): os montes, na ordem, e o desenho das peças.</summary>
    public sealed class PilesPanel
    {
        public List<PileRow> Rows { get; } = new List<PileRow>();

        /// <summary>Quantas peças estão guardadas em todos os montes (HTML: pecasEmMontes).</summary>
        public int Stored { get; set; }

        /// <summary>O desenho da peça pelo índice na mesa, para a grade do monte aberto (HTML: z5).</summary>
        public Func<int, PieceThumb> Thumb { get; set; }

        /// <summary>A mesa acesa: a grade usa o desenho aceso (HTML: mesa.luz).</summary>
        public bool Lit { get; set; }

        /// <summary>"Sugerir montes…" aparece: há Montes pela cor ou pela forma (HTML: ajuda().cor || ajuda().forma).</summary>
        public bool CanSuggest { get; set; }

        /// <summary>
        /// "Arrumar a mesa" aparece: há Montes pela cor e a mesa é do preset Aconchego (HTML: ajuda().cor e
        /// presetBase === "aconchego").
        /// </summary>
        public bool CanTidy { get; set; }

        /// <summary>D11 · há o que desfazer: o link "Desfazer" aparece na lista (HTML: a.podeDesfazer).</summary>
        public bool CanUndo { get; set; }
    }
}
