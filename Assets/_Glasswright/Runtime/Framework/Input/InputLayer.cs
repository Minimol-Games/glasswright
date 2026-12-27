namespace Glasswright.Framework.Input
{
    /// <summary>
    /// Camadas de UI que podem ficar por cima da cena e são donas do clique (A04), na ordem de prioridade do HTML
    /// (GWINPUT.topo, app.js L1031): a primeira aberta da lista é o topo.
    /// </summary>
    public enum InputLayer
    {
        /// <summary>Cena que toma a tela, como a Gazeta (NV.cine, GW94.lock): nem a pausa abre.</summary>
        Takeover,

        /// <summary>A bancada está aberta (GW.mode ≠ "house").</summary>
        Bench,

        /// <summary>Pausa (#gwPause).</summary>
        Pause,

        /// <summary>Cartão do dia (#gwDay).</summary>
        Day,

        /// <summary>Confirmação (#gwConf).</summary>
        Confirm,

        /// <summary>Trabalho avulso (NV.livreOpen).</summary>
        SideJob,

        /// <summary>Tela de papel (#gwL8, GWPAPEL).</summary>
        Paper,

        /// <summary>Cartão do próximo passo (#gwNext).</summary>
        NextStep,

        /// <summary>Banner, inclusive o modal do avanço de leitura.</summary>
        Banner,

        /// <summary>Fala modal do avanço de leitura (balão).</summary>
        Dialogue,
    }
}
