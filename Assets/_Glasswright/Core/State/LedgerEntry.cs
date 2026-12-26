using System.Collections.Generic;

namespace Glasswright.Core.State
{
    /// <summary>Uma linha do livro-caixa (de.caixa: d, t, v, s). HTML: GWL8 CX (L18672).</summary>
    public sealed class LedgerEntry
    {
        /// <summary>Dia do jogo (d).</summary>
        public int Day { get; set; }

        /// <summary>Motivo (t); o texto é montado pela UI na língua atual.</summary>
        public LedgerReason Reason { get; set; }

        /// <summary>Entrada (+) ou saída (−) de xelins (v).</summary>
        public int Amount { get; set; }

        /// <summary>Saldo depois da linha (s).</summary>
        public int Balance { get; set; }

        /// <summary>Encomendas, ferramenta ou discos do motivo, quando houver.</summary>
        public List<string> Ids { get; set; }

        /// <summary>Família da folha de vidro comprada.</summary>
        public string Family { get; set; }

        /// <summary>A folha comprada, pelo índice em <see cref="Glass.GlassSheets"/>; −1 sem ela.</summary>
        public int Sheet { get; set; } = -1;

        /// <summary>m² da folha comprada.</summary>
        public double SquareMeters { get; set; }
    }
}
