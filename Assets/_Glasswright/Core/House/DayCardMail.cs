namespace Glasswright.Core.House
{
    /// <summary>Os grupos do correio que o cartão do dia conta (HTML: NV.cartaoDia, rot).</summary>
    public enum DayCardMail
    {
        /// <summary>"pag": vale.</summary>
        Payment,

        /// <summary>"pres": pacote.</summary>
        Package,

        /// <summary>"postal": postal.</summary>
        Postcard,

        /// <summary>"agr": cartão (agradecimento, e as cartas da Lucy e do Sr. Hale).</summary>
        Card,

        /// <summary>"enc": carta de encomenda.</summary>
        OrderLetter,

        /// <summary>"car": carta avulsa.</summary>
        Letter,

        /// <summary>"disco": disco (e o catálogo).</summary>
        Record,
    }
}
