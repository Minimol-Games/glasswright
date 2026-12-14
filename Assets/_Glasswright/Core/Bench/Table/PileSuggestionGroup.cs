using System;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D08 · um grupo da janela "Sugerir montes" (HTML: o0, os itens de grupos): o nome (a base do monte que nasce), a
    /// cor e o desenho da amostra, a seção, a marca e o teste que diz se uma peça cabe nele.
    /// </summary>
    public sealed class PileSuggestionGroup
    {
        private readonly Func<TablePiece, bool> _test;

        internal PileSuggestionGroup(PileBase @base, Func<TablePiece, bool> test, bool marked, string swatch,
            PileSuggestionSection section)
        {
            Base = @base;
            _test = test;
            Marked = marked;
            Swatch = swatch;
            Section = section;
        }

        /// <summary>A base do nome do monte (HTML: base).</summary>
        public PileBase Base { get; }

        /// <summary>Marcado: as peças dele vão para um monte ao criar (HTML: marcado).</summary>
        public bool Marked { get; set; }

        /// <summary>A cor da amostra, em hex (HTML: cor).</summary>
        public string Swatch { get; }

        /// <summary>O desenho da amostra, a posição do grupo na lista módulo 7 (HTML: padrao).</summary>
        public int Pattern { get; internal set; }

        public PileSuggestionSection Section { get; }

        /// <summary>A peça cabe no grupo (HTML: testa).</summary>
        public bool Fits(TablePiece piece) => _test(piece);
    }
}
