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
    }
}
