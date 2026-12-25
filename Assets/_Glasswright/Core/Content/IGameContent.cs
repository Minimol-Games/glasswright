using System.Collections.Generic;
using Glasswright.Core.Economy;
using Glasswright.Core.Glass;
using Glasswright.Core.Options;
using Glasswright.Core.Windows;

namespace Glasswright.Core.Content
{
    /// <summary>
    /// O conteúdo de que as regras precisam (encomendas, agenda, títulos). No jogo vem dos ScriptableObjects
    /// gerados a partir de Data/Html; nos testes, direto dos JSON.
    /// </summary>
    public interface IGameContent
    {
        /// <summary>Ordem das encomendas da demo (HTML: NV.ordem = E01, E02, E03, E05, E06, E09).</summary>
        IReadOnlyList<string> OrderSequence { get; }

        /// <summary>Encomenda presencial, com visita e instalação (HTML: NV.cidade); as demais vêm por carta.</summary>
        bool IsCityOrder(string orderId);

        /// <summary>Termos de pagamento (M2: moedas, nível, sujas, parcial).</summary>
        OrderTerms Terms(string orderId);

        /// <summary>Prestígio que a entrega rende (M2.prestigio).</summary>
        int PrestigeReward(string orderId);

        /// <summary>Corte da encomenda (M2.corte: classico, radial, chumbo, estrutura).</summary>
        string Cut(string orderId);

        /// <summary>Tamanho nominal em peças (M2.tamanho).</summary>
        int NominalSize(string orderId);

        /// <summary>Peças que a ficha da carta conta no pagamento previsto: Z2.v10.alvo do vitral, ou M2.tamanho. HTML: NV.pagaPrev.</summary>
        int CardPieces(string orderId);

        /// <summary>Vidro necessário por família (NV.vidNeed).</summary>
        GlassAmounts GlassNeed(string orderId);

        /// <summary>Limiares de prestígio dos títulos, em ordem (f2.titulos[].pontos).</summary>
        IReadOnlyList<int> TitleThresholds { get; }

        /// <summary>As batidas da agenda (HTML: NV.AGENDA).</summary>
        IReadOnlyList<AgendaBeat> Agenda { get; }

        /// <summary>Preço do vidro por m², por família (NV.FAMPRECO).</summary>
        IReadOnlyDictionary<string, int> FamilyPrices { get; }

        /// <summary>Número de peças da mesa para vitral, corte, tamanho e escala (bancada z1).</summary>
        int PieceCount(string stainedGlass, string cut, int size, string scale);

        /// <summary>Repartição das cores de uma prancha da galeria; null usa a padrão (NV.galSplit).</summary>
        GlassAmounts GallerySplit(string stainedGlass);

        /// <summary>Preço de uma ferramenta na Glass Co.; 0 para o estojo da Ada (GWL8.FERR).</summary>
        int ToolPrice(string toolId);

        /// <summary>O vitral existe (Z2).</summary>
        bool HasStainedGlass(string stainedGlass);

        /// <summary>A forma do vão de um vitral (Z2: W, H, forma e silhueta; NV.geo).</summary>
        WindowShape StainedGlassShape(string stainedGlass);

        /// <summary>Vitral de uma encomenda, em maiúsculas (M2.vitral → V01…).</summary>
        string OrderStainedGlass(string orderId);

        /// <summary>Cômodo do cliente da encomenda (M2.comodo: cozinha, capela…), que decide o tipo de sujeira (D03).</summary>
        string OrderRoom(string orderId);

        /// <summary>Os discos na ordem do catálogo: o da casa e os N.º 1 a 12 (NV.DISCOS).</summary>
        IReadOnlyList<string> Records { get; }

        /// <summary>O disco está à venda na demo (NV.DISCOS: com preço e demo diferente de false).</summary>
        bool RecordForSale(string recordId);

        /// <summary>Preço do disco no catálogo (NV.DISCOS[].preco).</summary>
        int RecordPrice(string recordId);

        /// <summary>
        /// As opções de ofício e de mesa que o jeito de jogar e o nível da mesa governam, na ordem do HTML
        /// (Data/Html/common/options.json; D09).
        /// </summary>
        IReadOnlyList<GameOptionDefinition> Options { get; }
    }
}
