namespace Glasswright.Core.House
{
    /// <summary>
    /// A dica no alto da mesa do correio, pelo item e pelo passo. HTML: correio hint(n), mostrada por Oe.hint (#hint).
    /// </summary>
    public enum MailDeskHint
    {
        /// <summary>Nada no centro ainda (n.sub &lt; 1).</summary>
        None,

        /// <summary>"Ainda há correspondência no monte" (8ac3c19b).</summary>
        StillMailInThePile,

        /// <summary>"Nada mais por hoje" (72a70952).</summary>
        NothingMoreToday,

        /// <summary>A carta fechada: "Passe a espátula pela aba" (bbb051bc).</summary>
        RunTheSpatula,

        /// <summary>A carta aberta: "Leia com calma" (8b6c9cfb).</summary>
        ReadCalmly,

        /// <summary>A carta de encomenda aberta sem vidro na estante (a45ba101).</summary>
        ReadCalmlyShortOfGlass,

        /// <summary>O agradecimento aberto: "{A} prende na parede de memórias" (4cd4c9bc).</summary>
        ThanksToTheWall,

        /// <summary>O postal com a frente para cima: "Um postal. Vire para ler." (3017671f).</summary>
        TurnThePostcard,

        /// <summary>O verso do postal: "{A} guarda no caderno" (7f0593e2).</summary>
        PostcardToTheNotebook,

        /// <summary>O pagamento amarrado: "Puxe a ponta do barbante" (47064297).</summary>
        PullTheString,

        /// <summary>O pagamento aberto: "Os xelins vão para a lata" (2728834b).</summary>
        ShillingsToTheTin,

        /// <summary>O pacote da Glass Co. amarrado: "Um pacote: puxe a ponta do barbante" (eb9a42eb).</summary>
        PackagePullTheString,

        /// <summary>O pacote aberto: "Um pacote da Merrowby Glass Co." (GWL8TX ferramentas.pacote.item_correio).</summary>
        PackageFromGlassCo,

        /// <summary>O disco amarrado: "Um pacote chato, de Londres: puxe a ponta do barbante" (item_correio + f9c41854).</summary>
        RecordPullTheString,

        /// <summary>O disco aberto: a legenda da chegada (GWL8TX discos.chegada.legenda).</summary>
        RecordCaption,
    }
}
