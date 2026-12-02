using System.IO;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Newtonsoft.Json.Linq;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Support
{
    /// <summary>
    /// Lê as figuras das peças figurativas extraídas do HTML (Data/Html/common/figures.json: ftq_figPts e
    /// FTQ_FIG_VITRAL) para os testes do Core. Quando houver importador para ScriptableObject, o jogo lê por ele.
    /// </summary>
    public static class HtmlFigures
    {
        private const string Path = "Assets/_Glasswright/Data/Html/common/figures.json";
        private static FigureSet _set;

        public static FigureSet Set => _set ??= Load();

        private static FigureSet Load()
        {
            var root = JObject.Parse(File.ReadAllText(Path));
            var shapes = ((JObject)root["shapes"]!).Properties().ToDictionary(p => p.Name,
                p => p.Value.Select(q => new double2((double)q[0]!, (double)q[1]!)).ToArray());
            var byWindow = ((JObject)root["byWindow"]!).Properties().ToDictionary(p => p.Name,
                p => p.Value.Select(x => (string)x).ToArray());
            return new FigureSet(shapes, byWindow);
        }
    }
}
