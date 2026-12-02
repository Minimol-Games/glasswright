using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Flow;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>
    /// B02/B03/B07/B08 · o ciclo das encomendas contra a jogada real da v10.3 (Golden/flow-trace.json, gerado por
    /// Tools/extract/extract-trace.mjs). Cada chamada de topo vira um caso: monta o estado de antes, aplica a regra do
    /// Core e compara TODAS as chaves modeladas com o estado de depois (o que mudou e o que não podia mudar).
    /// </summary>
    public sealed class FlowTraceTests
    {
        private static readonly Dictionary<string, Action<Core.State.GameState, JArray>> Operations =
            new Dictionary<string, Action<Core.State.GameState, JArray>>
            {
                ["arrive"] = (s, a) => OrderFlow.Arrive(s, HtmlContent.Instance, a[0].Value<string>()),
                ["accept"] = (s, a) => OrderFlow.Accept(s, HtmlContent.Instance, a[0].Value<string>()),
                ["deliver"] = (s, a) => OrderFlow.Deliver(s, HtmlContent.Instance, a[0].Value<string>()),
                ["virarDia"] = (s, a) => DayFlow.TurnDay(s, HtmlContent.Instance),
                ["vidChega"] = (s, a) => GlassFlow.ArriveOrdered(s),
                ["galLevar"] = (s, a) => GalleryFlow.Take(s, HtmlContent.Instance, new BoardRequest(
                    a[0]["vitral"]!.Value<string>(), a[0]["corte"]!.Value<string>(), a[0]["tamanho"]!.Value<int>(), a[0]["escala"]!.Value<string>()),
                    quickOrderIfShort: false),
                ["galCaixoteFim"] = (s, a) => GalleryFlow.Pack(s),
            };

        private static IEnumerable<TestCaseData> Cases()
        {
            var trace = (JArray)Golden.File("flow-trace")["trace"]!;
            for (var i = 0; i < trace.Count; i++)
            {
                var call = (JObject)trace[i];
                var op = call.Value<string>("op");
                if (call.Value<int?>("depth") != 0 || !Operations.ContainsKey(op!) || call["before"] == null) continue;
                yield return new TestCaseData(i, call).SetName($"{op}[{i}] {call["args"]!.ToString(Newtonsoft.Json.Formatting.None)}");
            }
        }

        [TestCaseSource(nameof(Cases))]
        public void Operation_MatchesHtmlTrace(int index, JObject call)
        {
            var before = (JObject)call["before"]!;
            var changes = (JObject)call["changes"]!;
            var state = HtmlState.FromSnapshot(before);

            Operations[call.Value<string>("op")!](state, (JArray)call["args"]!);

            var actual = HtmlState.ToSnapshotKeys(state);
            var mismatches = new List<string>();
            foreach (var key in HtmlState.ModeledKeys)
            {
                var part = key.Substring(0, 2);
                var field = key.Substring(3);
                var expectedRaw = changes.ContainsKey(key) ? changes[key] : before[part]![field];
                var expected = HtmlState.Normalize(key, expectedRaw);
                if (!JsonEqual(expected, actual[key]))
                    mismatches.Add($"{key}\n    esperado: {expected?.ToString(Newtonsoft.Json.Formatting.None)}\n    obtido:   {actual[key]?.ToString(Newtonsoft.Json.Formatting.None)}");
            }
            Assert.IsEmpty(mismatches, string.Join("\n", mismatches));
        }

        /// <summary>Igualdade de JSON como o JS vê: 9 == 9.0, qualquer nulo == nulo, ordem das chaves importa.</summary>
        private static bool JsonEqual(JToken a, JToken b)
        {
            var aNull = HtmlState.IsNull(a);
            var bNull = HtmlState.IsNull(b);
            if (aNull || bNull) return aNull && bNull;
            if ((a.Type == JTokenType.Integer || a.Type == JTokenType.Float) && (b.Type == JTokenType.Integer || b.Type == JTokenType.Float))
                return a.Value<double>() == b.Value<double>();
            if (a is JObject oa && b is JObject ob)
            {
                var pa = oa.Properties().ToList();
                var pb = ob.Properties().ToList();
                return pa.Count == pb.Count && pa.Zip(pb, (x, y) => x.Name == y.Name && JsonEqual(x.Value, y.Value)).All(ok => ok);
            }
            if (a is JArray aa && b is JArray ab)
                return aa.Count == ab.Count && aa.Zip(ab, JsonEqual).All(ok => ok);
            return JToken.DeepEquals(a, b);
        }

        [Test]
        public void Trace_HasTopLevelCasesForEveryOperation()
        {
            var names = Cases().Select(c => c.TestName.Split('[')[0]).Distinct().ToList();
            CollectionAssert.IsSupersetOf(names, Operations.Keys);
        }
    }
}
