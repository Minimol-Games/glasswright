using Glasswright.Core.Glass;

namespace Glasswright.Core.State
{
    /// <summary>Uma prancha da galeria de Bath (HTML: de.gal na mesa, itens de de.prs na estante).</summary>
    public sealed class GalleryBoard
    {
        /// <summary>Desenho (vitral).</summary>
        public string StainedGlass { get; set; }

        /// <summary>Corte: classico, radial, chumbo, estrutura.</summary>
        public string Cut { get; set; }

        /// <summary>Tamanho pedido na pasta.</summary>
        public int Size { get; set; }

        /// <summary>Escala: "real" ou "curta".</summary>
        public string Scale { get; set; }

        /// <summary>Número de peças da mesa (HTML: z1).</summary>
        public int Pieces { get; set; }

        public BoardStage Stage { get; set; }

        /// <summary>Quanto a galeria paga (0 se o desenho já foi vendido igual e a bancada não paga de novo).</summary>
        public int Value { get; set; }

        /// <summary>Combinação já vendida antes (ja).</summary>
        public bool AlreadySold { get; set; }

        /// <summary>Vidro que a prancha usa (need).</summary>
        public GlassAmounts Need { get; set; } = new GlassAmounts();

        /// <summary>O vidro já saiu da estante (deb).</summary>
        public bool Debited { get; set; }

        /// <summary>Chave da combinação: vitral|corte|tamanho|escala. HTML: NV.prsChave.</summary>
        public string Key => BoardKey(StainedGlass, Cut, Size, Scale);

        public static string BoardKey(string stainedGlass, string cut, int size, string scale) =>
            stainedGlass + "|" + cut + "|" + size + "|" + scale;

        /// <summary>Chave da venda em Bath: vitral|corte|peças (outra chave, da bancada). HTML: f.galChave.</summary>
        public string SaleKey => SaleKeyOf(StainedGlass, Cut, Pieces);

        public static string SaleKeyOf(string stainedGlass, string cut, int pieces) => stainedGlass + "|" + cut + "|" + pieces;
    }
}
