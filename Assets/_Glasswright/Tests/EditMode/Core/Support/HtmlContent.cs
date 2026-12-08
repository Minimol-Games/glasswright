using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Content;
using Glasswright.Core.Economy;
using Glasswright.Core.Glass;
using Newtonsoft.Json.Linq;

namespace Glasswright.Core.Tests.Support
{
    /// <summary>
    /// Conteúdo do jogo lido dos dados extraídos do HTML (Data/Html). Só para os testes; no jogo,
    /// o conteúdo vem dos ScriptableObjects gerados pelos importadores.
    /// </summary>
    public sealed class HtmlContent : IGameContent
    {
        public static readonly HtmlContent Instance = new HtmlContent();

        private HtmlContent()
        {
            OrderSequence = HtmlData.House["ordem"]!.Select(t => t.Value<string>()).ToList();
            CityOrders = new HashSet<string>(((JObject)HtmlData.House["cidade"]!).Properties().Select(p => p.Name));
            TitleThresholds = HtmlData.Load("pt-BR/catalog.json")["titulos"]!.Select(t => t["pontos"]!.Value<int>()).ToList();
            Agenda = HtmlData.House["AGENDA"]!.Select(b => new AgendaBeat(
                b["t"]!.Value<string>() == "hist" ? BeatType.Story : b["t"]!.Value<string>() == "livre" ? BeatType.Free : BeatType.End,
                b["e"]?.Value<string>(),
                b["s"]?.Value<int>() ?? 1)).ToList();
        }

        private HashSet<string> CityOrders { get; }

        public IReadOnlyList<string> OrderSequence { get; }
        public IReadOnlyList<int> TitleThresholds { get; }
        public IReadOnlyList<AgendaBeat> Agenda { get; }

        public bool IsCityOrder(string orderId) => CityOrders.Contains(orderId);

        public OrderTerms Terms(string orderId)
        {
            var o = HtmlData.Orders[orderId]!;
            return new OrderTerms(o["moedas"]!.Value<int>(), o["nivel"]!.Value<int>(), o["sujas"]!.Value<int>(), o["parcial"]!.Value<int>());
        }

        public int PrestigeReward(string orderId) => HtmlData.Orders[orderId]!["prestigio"]!.Value<int>();

        public string Cut(string orderId) => HtmlData.Orders[orderId]!["corte"]!.Value<string>();

        public int NominalSize(string orderId) => HtmlData.Orders[orderId]!["tamanho"]!.Value<int>();

        public GlassAmounts GlassNeed(string orderId)
        {
            var (w, h) = HtmlData.OrderWindowSize(orderId);
            var split = HtmlData.House["VIDSPLIT"]![orderId];
            return GlassRules.Need(GlassRules.WindowArea(w, h), split == null ? null : HtmlData.Amounts(split));
        }

        public IReadOnlyDictionary<string, int> FamilyPrices => HtmlData.FamilyPrices();

        /// <summary>HTML: __gwX.z1 — número de peças, tirado dos valores dourados (Golden/pieces.json).</summary>
        public int PieceCount(string stainedGlass, string cut, int size, string scale)
        {
            foreach (var c in Golden.Cases("pieces", "pieces"))
                if (c.Args[0].Value<string>() == stainedGlass && c.Args[1].Value<string>() == cut &&
                    c.Args[2].Value<int>() == size && c.Args[3].Value<string>() == scale)
                    return c.Result.Value<int>();
            throw new KeyNotFoundException($"peças de {stainedGlass}|{cut}|{size}|{scale} fora dos dourados");
        }

        /// <summary>HTML: NV.galSplit — a repartição da primeira encomenda (na ordem do VIDSPLIT) com esse vitral.</summary>
        public GlassAmounts GallerySplit(string stainedGlass)
        {
            foreach (var p in ((JObject)HtmlData.House["VIDSPLIT"]!).Properties())
            {
                var order = HtmlData.Orders[p.Name];
                if (order != null && order["vitral"]!.Value<string>()!.ToUpperInvariant() == stainedGlass.ToUpperInvariant())
                    return HtmlData.Amounts(p.Value);
            }
            return null;
        }

        public bool HasStainedGlass(string stainedGlass) => HtmlData.Windows[stainedGlass] != null;

        public bool RecordForSale(string recordId) =>
            HtmlData.House["DISCOS"]!.Any(d => d.Value<string>("id") == recordId && (d.Value<int?>("preco") ?? 0) > 0 && d["demo"]?.Value<bool>() != false);

        public int RecordPrice(string recordId) =>
            HtmlData.House["DISCOS"]!.First(d => d.Value<string>("id") == recordId).Value<int?>("preco") ?? 0;

        public string OrderStainedGlass(string orderId) => HtmlData.Orders[orderId]!["vitral"]!.Value<string>()!.ToUpperInvariant();

        public string OrderRoom(string orderId) => HtmlData.Orders[orderId]!["comodo"]?.Value<string>();

        /// <summary>Preço de venda na Glass Co. (GWL8.FERR, Data/Html/pt-BR/glassco.json); 0 para o estojo da Ada.</summary>
        public int ToolPrice(string toolId)
        {
            foreach (var t in HtmlData.Load("pt-BR/glassco.json")["tools"]!)
                if (t.Value<string>("id") == toolId) return t["preco"]?.Type == JTokenType.Integer ? t.Value<int>("preco") : 0;
            return 0;
        }
    }
}
