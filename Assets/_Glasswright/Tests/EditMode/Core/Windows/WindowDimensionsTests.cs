using System.Linq;
using Glasswright.Core.Tests.Support;
using Glasswright.Core.Windows;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Windows
{
    /// <summary>C09 · as cotas de cada forma de janela, com o instrumento de cada uma (HTML: NV.cotas).</summary>
    public sealed class WindowDimensionsTests
    {
        private static string Key(DimensionKind k) => k switch
        {
            DimensionKind.Width => "w",
            DimensionKind.Height => "h",
            DimensionKind.Spring => "n",
            DimensionKind.Rise => "f",
            _ => "r",
        };

        private static string Tool(MeasuringTool t) => t switch
        {
            MeasuringTool.Tape => "fita",
            MeasuringTool.FoldingRule => "regua",
            _ => "compasso",
        };

        [Test]
        public void Of_EveryWindow_MatchesTheHtml()
        {
            var cases = ((JArray)Golden.File("house-geometry")["geometry"]["cases"]).ToList();
            Assert.Greater(cases.Count, 9);
            foreach (var c in cases)
            {
                var id = (string)c["args"][0];
                var expected = c["result"]["cotas"].Select(q => $"{q["k"]} {q["inst"]} {q["real"]}");
                var got = WindowDimensions.Of(HtmlContent.Instance.StainedGlassShape(id)).Select(d => $"{Key(d.Kind)} {Tool(d.Tool)} {d.Real}");
                CollectionAssert.AreEqual(expected.ToArray(), got.ToArray(), id);
            }
        }
    }
}
