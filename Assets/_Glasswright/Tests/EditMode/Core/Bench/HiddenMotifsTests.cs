using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D13 · motivo escondido (HTML: L0 e Se), contra Tests/Golden/window-details.json.</summary>
    public sealed class HiddenMotifsTests
    {
        private static readonly Dictionary<string, HiddenMotifKind> Kinds = new Dictionary<string, HiddenMotifKind>
        {
            ["gato"] = HiddenMotifKind.Cat, ["bola"] = HiddenMotifKind.Ball, ["oculos"] = HiddenMotifKind.Glasses,
            ["chave"] = HiddenMotifKind.Key, ["sino"] = HiddenMotifKind.Bell, ["mascara"] = HiddenMotifKind.Mask,
            ["joaninha"] = HiddenMotifKind.Ladybird, ["patas"] = HiddenMotifKind.Paws, ["peixe"] = HiddenMotifKind.Fish,
            ["assinatura"] = HiddenMotifKind.Signature, ["pincel"] = HiddenMotifKind.Brush,
            ["trem"] = HiddenMotifKind.Train,
        };

        private static JObject GoldenFile => Golden.File("window-details");

        private static IEnumerable<string> Windows() =>
            ((JObject)GoldenFile["motifs"]!).Properties().Select(p => p.Name);

        [TestCaseSource(nameof(Windows))]
        public void Place_EveryWindow_MatchesL0(string window)
        {
            var expected = (JObject)GoldenFile["motifs"]![window]!;
            var p = HiddenMotifs.Place(HtmlWindows.Get(window));
            Assert.IsNotNull(p);
            Assert.AreEqual(Kinds[(string)expected["motif"]!], p.Kind);
            Assert.AreEqual((double)expected["x"]!, p.Center.x, 1e-9);
            Assert.AreEqual((double)expected["y"]!, p.Center.y, 1e-9);
            Assert.AreEqual((double)expected["r"]!, p.Radius, 1e-9);
            Assert.AreEqual((bool)expected["light"]!, p.Light);
        }

        [TestCaseSource(nameof(Windows))]
        public void Draw_EveryWindow_MakesTheSameCanvasCallsAsSe(string window)
        {
            var canvas = new RecordingArtCanvas();
            HiddenMotifs.Draw(canvas, HtmlWindows.Get(window), (double)GoldenFile["scale"]!);
            canvas.AssertMatches((JArray)GoldenFile["calls"]![window + "/motif"]!, window);
        }

        [Test]
        public void Draw_TooSmall_DrawsNothing()
        {
            // O motivo do V10 tem raio 8,64 px: a 0,25 px por px fica com 2,16 px, abaixo do mínimo de 2,2.
            var canvas = new RecordingArtCanvas();
            HiddenMotifs.Draw(canvas, HtmlWindows.Get("V10"), .25);
            Assert.IsEmpty(canvas.Calls);
        }
    }
}
