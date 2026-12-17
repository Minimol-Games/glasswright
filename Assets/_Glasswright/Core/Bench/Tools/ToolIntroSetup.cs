namespace Glasswright.Core.Bench.Tools
{
    /// <summary>
    /// D10 · o que decide se a Ada apresenta as ferramentas na mesa e quais estão à mão (HTML: ftxQ, ftxTut, ftxA_disp,
    /// z5). O porte é sempre o jogo com a casa (HTML: gwCasaF() verdadeiro).
    /// </summary>
    public sealed class ToolIntroSetup
    {
        /// <summary>A fila inteira está ligada (HTML: ftxQ).</summary>
        public bool Queue { get; set; }

        /// <summary>O tutorial de 3 peças: a referência, o objetivo e a borda só depois de 3 peças (HTML: ftxTut).</summary>
        public bool Tutorial { get; set; }

        /// <summary>O jeito "só montar" (HTML: f.soMontar(), presetBase "purista"): as ferramentas não pedem nível.</summary>
        public bool SoloAssembly { get; set; }

        /// <summary>
        /// O nível da bancada na casa: o maior entre os vitrais que passaram pela bancada e a posição da encomenda na
        /// lista (0 no modo livre) (HTML: gwNivF(e4)).
        /// </summary>
        public int Level { get; set; }

        /// <summary>A mesa tem limpeza e a opção não a pula (HTML: z() &amp;&amp; oficio.limpeza !== "pular").</summary>
        public bool Cleaning { get; set; }

        /// <summary>O pano macio da Glass Co. está em uso (HTML: f.panoMacio()).</summary>
        public bool SoftCloth { get; set; }

        /// <summary>A opção da referência não está desligada (HTML: mesa.referencia !== "desligada").</summary>
        public bool ReferenceOn { get; set; }

        /// <summary>Os montes pela cor estão disponíveis (HTML: f.disponivel("bandejasCor")).</summary>
        public bool PilesByColor { get; set; }

        /// <summary>Os montes pela forma estão disponíveis (HTML: f.disponivel("bandejasForma")).</summary>
        public bool PilesByShape { get; set; }

        /// <summary>O localizador pode ser usado (HTML: f.disponivel("localizador")).</summary>
        public bool LocatorAvailable { get; set; }

        /// <summary>A lupa pode ser usada (HTML: f.disponivel("lupa")).</summary>
        public bool MagnifierAvailable { get; set; }

        /// <summary>
        /// A fila liga fora do "só montar" (HTML: ftxQ = (!a || gwCasaF()) &amp;&amp; !f.soMontar() &amp;&amp; !migrado
        /// &amp;&amp; !descoberta; na casa o save da bancada nasce novo, sem migrado nem descoberta).
        /// </summary>
        public static bool QueueOn(bool soloAssembly) => !soloAssembly;

        /// <summary>
        /// O tutorial de 3 peças: na primeira encomenda com a fila ligada, ou no "só montar" até a primeira peça, se a
        /// orientação não for "nenhuma" (HTML: ftxTut = !a &amp;&amp; e4 === 0 &amp;&amp; ftxQ || f.soMontar() &amp;&amp;
        /// !ferr._tut &amp;&amp; oficio.orientacao !== "nenhuma").
        /// </summary>
        /// <param name="free">Mesa do modo livre (HTML: a).</param>
        /// <param name="orderIndex">Posição da encomenda na lista, max(0, indexOf) (HTML: e4).</param>
        public static bool TutorialOn(bool free, int orderIndex, bool queue, bool soloAssembly, bool tutorialDone,
            bool guidanceNone) =>
            !free && orderIndex == 0 && queue || soloAssembly && !tutorialDone && !guidanceNone;
    }
}
