namespace Glasswright.Core.Options
{
    /// <summary>D09 · quem refaz uma opção governada pelo jeito de jogar ou pela mesa (Data/Html/common/options.json).</summary>
    public enum OptionScope
    {
        /// <summary>O jeito de jogar a refaz e ela conta para o "Personalizado" (HTML: I5).</summary>
        Preset,

        /// <summary>O jeito e a mesa a refazem e ela conta para o "Personalizado" (HTML: n4, as chaves de M0).</summary>
        Table,

        /// <summary>
        /// Registrada depois (HTML: ftq_novaOpcao): o ftq_padroesOpcoes a refaz quando o jeito ou a mesa mudam, mas
        /// ela não conta para o "Personalizado".
        /// </summary>
        Late,

        /// <summary>Só o padrão do jogo novo (HTML: ce; as etapas novas da v10, gw10 NOVAS).</summary>
        NewGame,
    }
}
