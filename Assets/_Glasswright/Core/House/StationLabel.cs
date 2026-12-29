namespace Glasswright.Core.House
{
    /// <summary>O que a etiqueta em cima da estação em foco diz (HTML: st.name, st.dyn e GW.benchLabel, em #label).</summary>
    public enum StationLabel
    {
        /// <summary>O nome da estação: "Porta da rua · Mapa".</summary>
        Name = 0,

        /// <summary>Estação coberta: "Puxar o lençol · {nome}" (66e4baf0).</summary>
        PullSheet,

        /// <summary>"Correspondência · sem cartas novas" (ee9f58b3), sem a tecla.</summary>
        NoNewMail,

        /// <summary>"Lata · {0} xelins" (be05d51f).</summary>
        TinCoins,

        /// <summary>A charrete com o vidro: "Charrete · {descarregar o vidro}" (7555704d).</summary>
        CartToUnload,

        /// <summary>"Mesa · painéis prontos para o caixote" (f518a07a).</summary>
        TablePanelsReady,

        /// <summary>"Mesa · retomar ({0} de {1})" (f4b69b75).</summary>
        TableResume,

        /// <summary>"Mesa · montar o vitral" (0a08744f).</summary>
        TableBuild,
    }
}
