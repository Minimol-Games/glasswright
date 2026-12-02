using System.Collections.Generic;
using System.IO;
using Glasswright.Core.Glass;
using Newtonsoft.Json.Linq;

namespace Glasswright.Core.Tests.Support
{
    /// <summary>
    /// Dados extraídos do HTML (Data/Html/), lidos só nos testes. No jogo, eles chegam ao Core
    /// pelos importadores de editor (ScriptableObjects), não por JSON.
    /// </summary>
    public static class HtmlData
    {
        private const string Dir = "Assets/_Glasswright/Data/Html";
        private static readonly Dictionary<string, JObject> Cache = new Dictionary<string, JObject>();

        public static JObject Load(string relativePath)
        {
            if (!Cache.TryGetValue(relativePath, out var obj))
                Cache[relativePath] = obj = JObject.Parse(File.ReadAllText(Path.Combine(Dir, relativePath)));
            return obj;
        }

        public static JObject House => Load("pt-BR/house.json");
        public static JObject Orders => Load("pt-BR/orders.json");
        public static JObject Windows => Load("common/windows.json");

        /// <summary>Lista ordenada de (id, valor) de um objeto JSON, na ordem do HTML.</summary>
        public static GlassAmounts Amounts(JToken obj)
        {
            var list = new GlassAmounts();
            foreach (var p in ((JObject)obj).Properties())
                list.Set(p.Name, p.Value.Value<double>());
            return list;
        }

        /// <summary>NV.FAMPRECO: preço por m² de cada família.</summary>
        public static IReadOnlyDictionary<string, int> FamilyPrices()
        {
            var prices = new Dictionary<string, int>();
            foreach (var p in ((JObject)House["FAMPRECO"]!).Properties())
                prices[p.Name] = p.Value.Value<int>();
            return prices;
        }

        /// <summary>Largura e altura (px do desenho) do vitral de uma encomenda.</summary>
        public static (int w, int h) OrderWindowSize(string orderId)
        {
            var stainedGlassId = Orders[orderId]!["vitral"]!.Value<string>()!.ToUpperInvariant();
            var v = Windows[stainedGlassId]!;
            return (v["W"]!.Value<int>(), v["H"]!.Value<int>());
        }
    }
}
