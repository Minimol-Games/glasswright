namespace Glasswright.Core.House
{
    /// <summary>O verbo que a estação mostra no foco e na pílula, quando ele muda com o estado (HTML: GWverboCasa).</summary>
    public enum StationVerb
    {
        /// <summary>O verbo próprio da estação (f.verb).</summary>
        Own = 0,

        /// <summary>Estação coberta: "Puxar o lençol" (e1a7a0e3).</summary>
        PullSheet,

        /// <summary>Mesa bloqueada: "Ver o que falta" (88dfa79d, GWbloqMesa).</summary>
        SeeWhatsMissing,

        /// <summary>Painéis prontos na mesa: "Levar ao caixote" (1989a272).</summary>
        TakeToTheCrate,

        /// <summary>Mesa livre para a bancada: "Montar o vitral" (71270b3b).</summary>
        BuildTheWindow,

        /// <summary>Painéis no cavalete do pátio: "Embalar tudo de uma vez" (bca6f37c).</summary>
        PackEverything,

        /// <summary>Caixote fechado da encomenda presencial: "Carregar na carroça" (b01a9eda).</summary>
        LoadTheCart,

        /// <summary>Caixote fechado da encomenda por carta: "Despachar com o Sr. Tobin" (fc478ab8).</summary>
        SendWithTobin,

        /// <summary>Prancha da galeria na mesa: "Montar o vitral da galeria" (81b4d7df).</summary>
        BuildTheGalleryWindow,

        /// <summary>Painel da galeria montado, no caixote do pátio: "Embalar para Bath" (90df02e4).</summary>
        PackForBath,

        /// <summary>Caixote da galeria pronto: "Ver o caixote" (5c1c7a4b).</summary>
        SeeTheCrate,

        /// <summary>Charrete com o caixote da galeria à espera: "Despachar para Bath" (4701167b).</summary>
        SendToBath,
    }
}
