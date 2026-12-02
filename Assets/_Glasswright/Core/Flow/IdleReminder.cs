namespace Glasswright.Core.Flow
{
    /// <summary>Lembrete do ócio a mostrar (B17).</summary>
    public enum IdleReminder
    {
        None,

        /// <summary>1ª manhã livre (batida 2): sugere a galeria. HTML: GWv8("galeria.sugestao_manha_livre").</summary>
        FreeMorning,

        /// <summary>Nada pendente há 90 s. HTML: GWv8("agenda.ocio.lembrete").</summary>
        NothingPending,
    }
}
