namespace Glasswright.Core.Options
{
    /// <summary>D09 · os ids do HTML do jeito de jogar e do nível da mesa (E0, H3), com o Mestre antigo.</summary>
    public static class PresetIds
    {
        public static string Id(PlayStyle style) => style switch
        {
            PlayStyle.Cozy => "aconchego",
            PlayStyle.Purist => "purista",
            _ => "oficina",
        };

        public static string Id(TableLevel level) => level switch
        {
            TableLevel.Calm => "tranquila",
            TableLevel.Challenge => "desafio",
            _ => "normal",
        };

        /// <summary>
        /// O jeito de um id do HTML. "mestre" é a Oficina na mesa de Desafio (HTML: aplicarPreset, que troca o
        /// mestre por oficina e desafio); <paramref name="forcedLevel"/> só vem nele.
        /// </summary>
        public static bool TryParsePreset(string id, out PlayStyle style, out TableLevel? forcedLevel)
        {
            forcedLevel = null;
            switch (id)
            {
                case "aconchego": style = PlayStyle.Cozy; return true;
                case "oficina": style = PlayStyle.Workshop; return true;
                case "purista": style = PlayStyle.Purist; return true;
                case "mestre": style = PlayStyle.Workshop; forcedLevel = TableLevel.Challenge; return true;
                default: style = PlayStyle.Workshop; return false;
            }
        }

        public static bool TryParseTable(string id, out TableLevel level)
        {
            switch (id)
            {
                case "tranquila": level = TableLevel.Calm; return true;
                case "normal": level = TableLevel.Normal; return true;
                case "desafio": level = TableLevel.Challenge; return true;
                default: level = TableLevel.Normal; return false;
            }
        }
    }
}
