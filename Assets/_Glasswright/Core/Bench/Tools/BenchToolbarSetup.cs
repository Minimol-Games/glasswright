using System;
using System.Collections.Generic;

namespace Glasswright.Core.Bench.Tools
{
    /// <summary>
    /// D08 · o que decide os botões da barra da mesa e as linhas do Estojo (HTML: R1, z5, f.disponivel,
    /// gw103_barraExtra, gw103_estojo).
    /// </summary>
    public sealed class BenchToolbarSetup
    {
        /// <summary>Vitrais que já passaram pela bancada (HTML: de.ferrNiv, gwNivF), que liberam ferramentas.</summary>
        public int Level { get; set; }

        /// <summary>A referência não está desligada nas opções, ou está à vista (HTML: E !== null || mesa.referencia).</summary>
        public bool ReferenceOn { get; set; }

        /// <summary>A opção do localizador (HTML: mesa.localizador; "comprado" fora dos presets).</summary>
        public ToolAccess Locator { get; set; } = ToolAccess.Bought;

        /// <summary>A opção da lupa (HTML: mesa.lupa; "comprada" fora dos presets).</summary>
        public ToolAccess Magnifier { get; set; } = ToolAccess.Bought;

        /// <summary>A mesa tem limpeza: o pano entra na barra (HTML: z()).</summary>
        public bool Cleaning { get; set; }

        /// <summary>A economia é de xelins, e as ferramentas da loja aparecem trancadas (HTML: f.economia === "moedas").</summary>
        public bool Coins { get; set; } = true;

        /// <summary>Ferramentas compradas (<see cref="State.GameState.OwnedTools"/>; HTML: f.tem).</summary>
        public IReadOnlyCollection<string> Owned { get; set; } = Array.Empty<string>();

        /// <summary>Pagas, no pacote de amanhã (<see cref="State.GameState.Package"/>; HTML: NV.pkgWay).</summary>
        public IReadOnlyCollection<string> Package { get; set; } = Array.Empty<string>();

        /// <summary>O preço de uma ferramenta da Glass Co. (<see cref="Content.IGameContent.ToolPrice"/>).</summary>
        public Func<string, int> Price { get; set; } = _ => 0;
    }
}
