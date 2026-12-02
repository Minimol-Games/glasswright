namespace Glasswright.Core.State
{
    /// <summary>Tipo do item do correio (HTML: m.k).</summary>
    public enum MailKind
    {
        /// <summary>"ada": a carta da Ada que abre o jogo.</summary>
        Ada,

        /// <summary>"enc": carta de encomenda.</summary>
        Order,

        /// <summary>"agr": agradecimento de cliente por carta.</summary>
        Thanks,

        /// <summary>"pag": pagamento (barbante e moedas).</summary>
        Payment,

        /// <summary>"pres": pacote (ferramentas da Glass Co.).</summary>
        Package,

        /// <summary>"postal": postal da Ada.</summary>
        Postcard,

        /// <summary>"car": carta avulsa das batidas da agenda.</summary>
        Letter,

        /// <summary>"disco": disco pedido pelo catálogo.</summary>
        Record,
    }
}
