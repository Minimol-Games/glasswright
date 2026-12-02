using Unity.Mathematics;

namespace Glasswright.Core.Glass
{
    /// <summary>
    /// B09 · galeria de Bath (v10.3): tamanho e área de uma prancha pelo número de peças, vidro necessário
    /// e quanto a galeria paga. Limiares de peças: 60, 120, 200, 320, 450.
    /// </summary>
    public static class GalleryRules
    {
        /// <summary>Peças usadas quando a prancha não diz (HTML: +pecas || 48).</summary>
        public const int DefaultPieces = 48;

        private static readonly int[] PieceLimits = { 60, 120, 200, 320, 450 };
        private static readonly double[] Areas = { 0.25, 0.55, 0.95, 1.5, 2.2, 3.2 };
        private static readonly int[] BaseValues = { 45, 100, 170, 270, 400, 560 };

        /// <summary>Acréscimo fora do corte clássico. HTML: gw103_galValor, ×1,1.</summary>
        public const double NonClassicFactor = 1.1;

        /// <summary>Uma cópia de vitral já vendido paga 60%. HTML: gw103_galValor.</summary>
        public const double CopyFactor = 0.6;

        /// <summary>Bônus da estreia de cada desenho em Bath. HTML: gw103_galValor, +10.</summary>
        public const int PremiereBonus = 10;

        /// <summary>Repartição das cores quando nenhuma encomenda usa o vitral. HTML: NV.galSplit.</summary>
        public static GlassAmounts DefaultSplit() =>
            new GlassAmounts().Set("az", 0.4).Set("am", 0.35).Set("cl", 0.25);

        /// <summary>
        /// Categoria de tamanho (0 Bandeira, 1 Meia janela, 2 Janela, 3 Janela larga, 4 Janela grande, 5 Vitral de igreja).
        /// HTML: NV.galTamNome; 0 peças conta como 48.
        /// </summary>
        public static int SizeCategory(int pieces) => Category(pieces == 0 ? DefaultPieces : pieces);

        /// <summary>Área em m² da prancha. HTML: NV.galArea; 0 peças conta como 48.</summary>
        public static double Area(int pieces) => Areas[SizeCategory(pieces)];

        /// <summary>Vidro necessário: a área da galeria com a repartição do vitral. HTML: NV.galNeed.</summary>
        public static GlassAmounts Need(int pieces, GlassAmounts split) =>
            GlassRules.Need(Area(pieces), split ?? DefaultSplit());

        /// <summary>
        /// Quanto a galeria paga. HTML: bancada gw103_galValor (v10.3): base pelo número de peças (0 peças conta como 0),
        /// ×1,1 fora do clássico; cópia de um já vendido paga 60%; senão, +10 se o desenho estreia em Bath.
        /// Com a economia desligada (preset Purista), a galeria não paga: quem chama decide.
        /// </summary>
        public static int SaleValue(int pieces, bool classicCut, bool alreadySold, bool designShown)
        {
            var value = (double)BaseValues[Category(pieces)];
            if (!classicCut) value = JsRound(value * NonClassicFactor);
            if (alreadySold) return (int)JsRound(value * CopyFactor);
            if (!designShown) value += PremiereBonus;
            return (int)value;
        }

        private static int Category(int pieces)
        {
            for (var i = 0; i < PieceLimits.Length; i++)
                if (pieces <= PieceLimits[i]) return i;
            return PieceLimits.Length;
        }

        /// <summary>Math.round do JS = math.floor(x + 0.5) (CONVENCOES §5).</summary>
        private static double JsRound(double x) => math.floor(x + 0.5);
    }
}
