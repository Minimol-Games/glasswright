using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Glasswright.Core.Tests.Support
{
    /// <summary>
    /// Lê os dourados dos cortes: Tests/Golden/cuts/&lt;corte&gt;/&lt;vitral&gt;.json, gerados por
    /// Tools/extract/extract-cuts.mjs. Cada arquivo tem { source, window, cut, cases: [{ size, info, pecas, … }] }.
    /// </summary>
    public static class GoldenCuts
    {
        private const string Dir = "Assets/_Glasswright/Tests/Golden/cuts";

        /// <summary>Um caso por vitral × tamanho do corte, prontos para [TestCaseSource].</summary>
        public static IEnumerable<GoldenCutCase> Cases(string cut) =>
            Directory.GetFiles(Path.Combine(Dir, cut), "*.json").OrderBy(f => f, System.StringComparer.Ordinal)
                .SelectMany(f =>
                {
                    var root = JObject.Parse(File.ReadAllText(f));
                    var window = (string)root["window"];
                    return ((JArray)root["cases"]!).Select(c => new GoldenCutCase(cut, window, (int)c["size"]!, (JObject)c));
                });
    }

    /// <summary>Um caso dourado de corte. ToString vira o nome do teste no Test Runner.</summary>
    public sealed class GoldenCutCase
    {
        public GoldenCutCase(string cut, string window, int size, JObject data)
        {
            Cut = cut;
            Window = window;
            Size = size;
            Data = data;
        }

        public string Cut { get; }
        public string Window { get; }
        public int Size { get; }
        public JObject Data { get; }

        public override string ToString() => $"{Cut} {Window} {Size}";
    }
}
