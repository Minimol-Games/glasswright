using System.Collections.Generic;
using System.IO;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Newtonsoft.Json.Linq;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Support
{
    /// <summary>
    /// Lê os vitrais extraídos do HTML (Data/Html/common/windows.json, o Z2 da bancada) para os testes do Core.
    /// Quando houver importador para ScriptableObject, o jogo lê os mesmos dados por ele.
    /// </summary>
    public static class HtmlWindows
    {
        private const string Path = "Assets/_Glasswright/Data/Html/common/windows.json";
        private static JObject _root;
        private static readonly Dictionary<string, StainedGlass> Cache = new Dictionary<string, StainedGlass>();

        public static IEnumerable<string> Ids => Root.Properties().Select(p => p.Name);

        public static StainedGlass Get(string id)
        {
            if (Cache.TryGetValue(id, out var glass)) return glass;
            var v = (JObject)Root[id]!;
            var regions = ((JArray)v["regioes"]!).Select(r => new StainedGlassRegion(
                Points((JArray)r["pts"]!), (string)r["cor"], (string)r["vidro"], (string)r["tag"])).ToList();
            glass = new StainedGlass(id, (string)v["forma"], (double)v["W"]!, (double)v["H"]!,
                Points((JArray)v["silhueta"]!), regions, (bool?)v["v10"]?["fixo"] == true,
                ((JArray)v["pintura"] ?? new JArray()).Select(p => new PaintStroke((double)p["w"]!, Points((JArray)p["pts"]!))).ToList(),
                (double)v["largura_chumbo"]!);
            Cache[id] = glass;
            return glass;
        }

        private static JObject Root => _root ??= JObject.Parse(File.ReadAllText(Path));

        private static double2[] Points(JArray pts) =>
            pts.Select(p => new double2((double)p[0]!, (double)p[1]!)).ToArray();
    }
}
