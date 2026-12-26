namespace Glasswright.Core.Bench.Tools
{
    /// <summary>
    /// D09 · as opções do jogo que decidem as ferramentas da loja na mesa e o "Arrumar a mesa" (HTML: mesa.localizador,
    /// mesa.lupa, mesa.bandejas e f.s.presetBase === "aconchego").
    /// </summary>
    public sealed class BenchToolOptions
    {
        public BenchToolOptions(ToolAccess locator, ToolAccess magnifier, ToolAccess pileHelp, bool cozy)
        {
            Locator = locator;
            Magnifier = magnifier;
            PileHelp = pileHelp;
            Cozy = cozy;
        }

        /// <summary>Localizador (L03; HTML: mesa.localizador).</summary>
        public ToolAccess Locator { get; }

        /// <summary>Lupa (L04; HTML: mesa.lupa).</summary>
        public ToolAccess Magnifier { get; }

        /// <summary>Montes pela cor (L01) e pela forma (L02) (HTML: mesa.bandejas).</summary>
        public ToolAccess PileHelp { get; }

        /// <summary>O jogo é do jeito Aconchego: a mesa mostra "Arrumar a mesa" (HTML: presetBase "aconchego").</summary>
        public bool Cozy { get; }

        /// <summary>
        /// O nível da bancada: o maior entre os vitrais que já passaram por ela e a posição da encomenda na lista (HTML:
        /// gwNivF(e4), max(e4, de.ferrNiv)).
        /// </summary>
        public int Level { get; set; }

        /// <summary>D10 · a Ada apresenta as ferramentas uma a uma (HTML: ftxQ).</summary>
        public bool Intro { get; set; }

        /// <summary>D10 · o tutorial de 3 peças (HTML: ftxTut).</summary>
        public bool Tutorial { get; set; }

        /// <summary>O jeito "só montar": as ferramentas não pedem nível (HTML: f.soMontar()).</summary>
        public bool SoloAssembly { get; set; }

        /// <summary>D10 · a mão-guia está ligada (HTML: mesa.mao_guia === "ligada").</summary>
        public bool GuideHand { get; set; } = true;

        /// <summary>D11 · a mesa é o Desafio de verdade: completar dá o selo (HTML: f.mesaDesafio).</summary>
        public bool Challenge { get; set; }

        /// <summary>
        /// D11 · o jogo conta recordes em vez de xelins: a barra do topo mostra o relógio e a da mesa não mostra as
        /// ferramentas trancadas (HTML: f.economia, J1 e gw103_barraExtra).
        /// </summary>
        public bool CountsRecords { get; set; }

        /// <summary>
        /// D01 · a mesa é da galeria (HTML: e.livre): sem a mão-guia nem as mãos dos gestos, salvo a do girar.
        /// </summary>
        public bool Free { get; set; }

        /// <summary>D11 · a encomenda da Lucy, sem a dica do segredo (HTML: ms, o === "E01").</summary>
        public bool FirstOrder { get; set; }

        /// <summary>
        /// O valor de uma opção de ferramenta da loja (HTML: disponivel: "ligad…" sempre, "comprad…" só comprada,
        /// o resto nunca).
        /// </summary>
        public static ToolAccess Access(string value) =>
            value != null && value.StartsWith("ligad") ? ToolAccess.Always
            : value != null && value.StartsWith("comprad") ? ToolAccess.Bought
            : ToolAccess.Never;
    }
}
