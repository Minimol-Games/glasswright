namespace Glasswright.Core.House
{
    /// <summary>C12 · a dica no alto do mapa. HTML: ln("mapa") hint0.</summary>
    public enum MapHint
    {
        /// <summary>"Falta vidro: {0}. Compre na Merrowby Glass Co., pelo mapa." (d763378b)</summary>
        BuyGlass,

        /// <summary>"Próxima parada: {0} ({1})", o lugar e a linha da etiqueta (66beda05).</summary>
        NextStop,

        /// <summary>"Nada para fazer na cidade. Volte para casa." (3e5e3f2c)</summary>
        GoHome,

        /// <summary>"Encomenda de {0}: sem visita…", a cidade (8ece1ce7).</summary>
        ByLetter,

        /// <summary>"Nada para entregar ainda…", o primeiro nome (3563e54d).</summary>
        StillInWorkshop,

        /// <summary>"Dia livre. A Merrowby Glass Co. está aberta." (1a86f81c)</summary>
        FreeDay,

        /// <summary>"Merrowby Glass Co. aberta · vidro e ferramentas" (f6cb6028)</summary>
        GlassCoOpen,

        /// <summary>"Nada para fazer na cidade. As encomendas chegam pelo correio." (1dfc0f42)</summary>
        NothingToDo,
    }
}
