using Glasswright.Core.Bench.Cuts;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D13 · o chumbo do corte de chumbo dos desenhos da v10 (HTML: gw10_chumbo). Lá a peça solta é só vidro: o chumbo se
    /// fecha em volta de cada encaixada (gw10_traco no pathAlvo) e o perfil em U da moldura contorna a silhueta, depois
    /// da camada do vidro e antes do bloom. Larguras em múltiplos de g = largura_chumbo·s (px da mesa).
    /// </summary>
    public static class V10Lead
    {
        /// <summary>Traço escuro do chumbo das encaixadas, O6 (HTML: gw10_traco, g·1,06).</summary>
        public const double PieceOuter = 1.06;

        /// <summary>Alma do chumbo das encaixadas, #4B4954 (HTML: gw10_traco, g·,44).</summary>
        public const double PieceCore = .44;

        /// <summary>Brilho do chumbo das encaixadas, branco ,16 (HTML: gw10_traco, max(,6, g·,14)).</summary>
        public const double PieceHighlight = .14;

        /// <summary>Deslocamento do brilho para cima e para a esquerda (HTML: gw10_traco, translate(−g·,12, −g·,12)).</summary>
        public const double PieceHighlightOffset = .12;

        /// <summary>Alfa do brilho das encaixadas (HTML: rgba(255,255,255,,16)).</summary>
        public const double PieceHighlightAlpha = .16;

        /// <summary>Traço escuro do perfil em U da moldura, O6 (HTML: gw10_chumbo, g·2,6).</summary>
        public const double FrameOuter = 2.6;

        /// <summary>Alma do perfil em U, #4B4954 (HTML: gw10_chumbo, g·1,1).</summary>
        public const double FrameCore = 1.1;

        /// <summary>Brilho do perfil em U, branco ,14 (HTML: gw10_chumbo, max(,6, g·,3)).</summary>
        public const double FrameHighlight = .3;

        /// <summary>Alfa do brilho do perfil em U (HTML: rgba(255,255,255,,14)).</summary>
        public const double FrameHighlightAlpha = .14;

        /// <summary>Largura mínima dos brilhos, em px da mesa (HTML: Math.max(,6, …)).</summary>
        public const double MinHighlight = .6;

        /// <summary>
        /// Se a mesa fecha o chumbo em volta das encaixadas: desenho da v10 no corte de chumbo (HTML: gw10_ativo).
        /// </summary>
        public static bool IsActive(StainedGlass glass, CutKind cut) => glass.OnePiecePerRegion && cut == CutKind.Lead;

        /// <summary>A largura g do chumbo em px da mesa (HTML: largura_chumbo·s).</summary>
        public static double Width(StainedGlass glass, double tableScale) => glass.LeadWidth * tableScale;

        /// <summary>A largura de um brilho com o fator <paramref name="factor"/> (HTML: Math.max(,6, g·fator)).</summary>
        public static double Highlight(double width, double factor) =>
            width * factor < MinHighlight ? MinHighlight : width * factor;
    }
}
