namespace Glasswright.Core.Bench.Table
{
    /// <summary>D08 · de onde vem o nome de um monte (HTML: monte.base.k).</summary>
    public enum PileBaseKind
    {
        /// <summary>"Monte N" (HTML: k "n").</summary>
        Number,

        /// <summary>"Cantos" (HTML: k "canto").</summary>
        Corner,

        /// <summary>"Bordas" (HTML: k "borda").</summary>
        Border,

        /// <summary>"Chumbo" (HTML: k "chumbo").</summary>
        Lead,

        /// <summary>O plural da cor, "Azuis" (HTML: k "cor").</summary>
        Color,

        /// <summary>"Anel N" do radial (HTML: k "anel").</summary>
        Ring,

        /// <summary>"Duas abas"… do clássico (HTML: k "abas").</summary>
        Tabs,

        /// <summary>"Pequenas", "Alongadas" ou "Largas" (HTML: k "tam").</summary>
        Size,

        /// <summary>"Detalhes" (HTML: k "detalhe").</summary>
        Detail,

        /// <summary>"Figuras" (HTML: k "figura").</summary>
        Figure,

        /// <summary>"Duas cores" (HTML: k "mista").</summary>
        Mixed,

        /// <summary>"Vidros" da Estrutura (HTML: k "vidros").</summary>
        Glass,

        /// <summary>"Verdes do fundo" (HTML: k "fundo").</summary>
        Background,

        /// <summary>"Amarelos da moldura" (HTML: k "moldura").</summary>
        Frame,

        /// <summary>A etiqueta da região do desenho, "Penas" (HTML: k "tag").</summary>
        Tag,
    }
}
