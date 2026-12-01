using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Glasswright.Core.Tests.Support
{
    /// <summary>
    /// Lê os valores dourados de Tests/Golden/&lt;arquivo&gt;.json (gerados por Tools/extract/extract-golden.mjs).
    /// Cada grupo tem { source, cases: [{ args, result }] }.
    /// </summary>
    public static class Golden
    {
        private const string Dir = "Assets/_Glasswright/Tests/Golden";
        private static readonly Dictionary<string, JObject> Cache = new Dictionary<string, JObject>();

        public static JObject File(string name)
        {
            if (!Cache.TryGetValue(name, out var obj))
                Cache[name] = obj = JObject.Parse(System.IO.File.ReadAllText(Path.Combine(Dir, name + ".json")));
            return obj;
        }

        /// <summary>Casos de um grupo, prontos para [TestCaseSource].</summary>
        public static IEnumerable<GoldenCase> Cases(string file, string group) =>
            ((JArray)File(file)[group]!["cases"]!)
                .Select((c, i) => new GoldenCase(group, i, (JArray)c["args"]!, c["result"]!));
    }

    /// <summary>Um caso dourado. ToString vira o nome do teste no Test Runner.</summary>
    public sealed class GoldenCase
    {
        public GoldenCase(string group, int index, JArray args, JToken result)
        {
            Group = group;
            Index = index;
            Args = args;
            Result = result;
        }

        public string Group { get; }
        public int Index { get; }
        public JArray Args { get; }
        public JToken Result { get; }

        public override string ToString() => $"{Group}[{Index}] {Args.ToString(Newtonsoft.Json.Formatting.None)}";
    }
}
