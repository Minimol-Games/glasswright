namespace Glasswright.Core.House
{
    /// <summary>O verbo da estação na pílula do A (HTML: GWverboCasa).</summary>
    public enum StationVerb
    {
        /// <summary>Uma estação que o HTML não conhece: fica com o nome dela.</summary>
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

        /// <summary>A correspondência: "Abrir" (bf763df7).</summary>
        Open,

        /// <summary>"Abrir o caderno" (e90815dc).</summary>
        OpenTheNotebook,

        /// <summary>A porta da rua e o portão: "Abrir o mapa" (9a4863d2).</summary>
        OpenTheMap,

        /// <summary>"Olhar as memórias" (083a81e2).</summary>
        LookAtTheMemories,

        /// <summary>A prateleira da loja: "Ver as ferramentas" (95055313).</summary>
        SeeTheTools,

        /// <summary>"Ver o gramofone" (82c60619).</summary>
        SeeTheGramophone,

        /// <summary>A estante de vidro e a de pranchas: "Ver a estante" (6004807e).</summary>
        SeeTheRack,

        /// <summary>"Fazer carinho" (e7100dc1).</summary>
        StrokeTheCat,

        /// <summary>"Olhar a lata" (9d10065c).</summary>
        LookAtTheTin,

        /// <summary>O quadro de encomendas e o de ferramentas: "Olhar o quadro" (dc6b9a06).</summary>
        LookAtTheBoard,

        /// <summary>"Olhar o calendário" (d51c5de7).</summary>
        LookAtTheCalendar,

        /// <summary>"Olhar a foto" (69573c02).</summary>
        LookAtThePhoto,

        /// <summary>"Olhar a placa" (8c376142).</summary>
        LookAtTheSign,

        /// <summary>As portas entre os cômodos: "Atravessar" (e0e7746c).</summary>
        Cross,

        /// <summary>As outras estações que se veem de perto: "Olhar" (30fc6a99).</summary>
        Look,
    }
}
