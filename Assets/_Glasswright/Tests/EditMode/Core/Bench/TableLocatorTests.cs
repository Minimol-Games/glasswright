using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Glasswright.Core.Bench;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D08 · o localizador contra a bancada real do HTML (localizar, atualizar, tentarEncaixe e o desenho do
    /// _desenharLocalizador): Tests/Golden/bench-locator.json, gerado por Tools/extract/extract-bench-locator.mjs.
    /// </summary>
    public sealed class TableLocatorTests
    {
        private const double Tolerance = 1e-9;

        private static IEnumerable<TestCaseData> Cases() =>
            ((JArray)Golden.File("bench-locator")["cases"]!).Select(c => new TestCaseData((string)c["name"])
                .SetName("Locator_" + (string)c["name"]));

        private static JObject Case(string name) =>
            (JObject)((JArray)Golden.File("bench-locator")["cases"]!).First(c => (string)c["name"] == name);

        private static BenchTable Table(JObject c)
        {
            var glass = HtmlWindows.Get((string)c["window"]);
            var kind = (string)c["cut"];
            var size = BenchSizeRules.TableSize(kind, (int)c["size"]!, false) ?? 0;
            var cut = CutGenerator.Generate(glass, CutKinds.FromHtmlId(kind), size, HtmlFigures.Set);
            var table = new BenchTable(glass, cut, new TableSetup
            {
                Seed = (uint)c["seed"]!, Rotation = true, Flips = true, ReducedMotion = false,
            });
            table.FinishMotion();
            return table;
        }

        [TestCaseSource(nameof(Cases))]
        public void Locator_MatchesHtml(string name)
        {
            var c = Case(name);
            var t = Table(c);
            var locator = t.Locator;
            var k = 0;
            foreach (JObject step in (JArray)c["steps"]!)
            {
                var at = $"{name} passo {k++} ({step["op"]})";
                var reduced = false;
                switch ((string)step["op"])
                {
                    case "locate":
                        locator.Locate(step["piece"]!.Type == JTokenType.Null ? null : t.Pieces[(int)step["piece"]!]);
                        break;
                    case "advance":
                        locator.Advance((double)step["dt"]!);
                        break;
                    case "reduced":
                        reduced = true;
                        break;
                    case "snap":
                        var p = t.Pieces[(int)step["piece"]!];
                        p.Position = p.Target;
                        p.Rotation = 0;
                        p.Back = false;
                        Assert.AreEqual((bool)step["snapped"]!, t.TrySnap(p), at + ": encaixe");
                        break;
                }
                var loc = (JObject)step["loc"]!;
                Assert.AreEqual(loc["piece"]!.Type == JTokenType.Null ? -1 : (int)loc["piece"]!,
                    locator.Piece?.Index ?? -1, at + ": peça");
                Assert.AreEqual((int)loc["step"]!, locator.Step, at + ": passo");
                Assert.AreEqual((double)loc["t"]!, locator.Time, Tolerance, at + ": tempo");
                Draw((JArray)step["draw"]!, locator, reduced, at);
            }
        }

        // O que o _desenharLocalizador grava: a região (roundRect, fill, stroke) ou as três passadas do contorno.
        private static void Draw(JArray draw, TableLocator locator, bool reduced, string at)
        {
            if (locator.Piece == null || locator.Step == 0)
            {
                Assert.AreEqual(0, draw.Count, at + ": sem desenho");
                return;
            }
            var pulse = locator.Pulse(reduced);
            if (locator.Step < 3)
            {
                var r = locator.Region();
                var args = draw[0]["args"]!.Select(a => (double)a).ToArray();
                Assert.AreEqual(args[0], r.x, Tolerance, at + ": x");
                Assert.AreEqual(args[1], r.y, Tolerance, at + ": y");
                Assert.AreEqual(args[2], r.z, Tolerance, at + ": largura");
                Assert.AreEqual(args[3], r.w, Tolerance, at + ": altura");
                Assert.AreEqual(args[4], TableLocator.RegionRadius, at + ": raio");
                Assert.AreEqual(Alpha((string)draw[1]["fill"]), TableLocator.FillAlpha(pulse), Tolerance, at + ": fill");
                Assert.AreEqual(Alpha((string)draw[2]["stroke"]), TableLocator.StrokeAlpha(pulse), Tolerance,
                    at + ": stroke");
                Assert.AreEqual((double)draw[2]["width"]!, TableLocator.RegionWidth, at + ": largura do traço");
                return;
            }
            Assert.AreEqual(TableLocator.GlowLayers.Length, draw.Count, at + ": passadas");
            for (var i = 0; i < draw.Count; i++)
            {
                var layer = TableLocator.GlowLayers[i];
                Assert.AreEqual("strokePath", (string)draw[i]["call"], at);
                Assert.AreEqual((double)draw[i]["width"]!, TableLocator.GlowWidth(pulse) * layer.x, Tolerance,
                    $"{at}: largura {i}");
                Assert.AreEqual(Alpha((string)draw[i]["stroke"]), TableLocator.GlowAlpha(pulse) * layer.y, Tolerance,
                    $"{at}: alfa {i}");
            }
        }

        private static double Alpha(string rgba) =>
            double.Parse(rgba.Substring(rgba.LastIndexOf(',') + 1).TrimEnd(')'), CultureInfo.InvariantCulture);

        [TestCaseSource(nameof(Cases))]
        public void Radius_MatchesHtml(string name)
        {
            var c = Case(name);
            var t = Table(c);
            foreach (JArray r in (JArray)c["radii"]!)
                Assert.AreEqual((double)r[1], TableLocator.Radius(t, t.Pieces[(int)r[0]]), 1e-6, $"{name}: peça {r[0]}");
        }

        [Test]
        public void TargetPath_StartsAtTheTargetOffset()
        {
            var t = Table(Case("v04-classico-48"));
            var p = t.Pieces[0];
            var path = TableLocator.TargetPath(t, p);
            var first = p.Shape.Paths[0][0];
            var expected = p.Target + (first - p.Shape.Center) * t.BoardScale;
            Assert.AreEqual(expected.x, path[0][0].x, 1e-9);
            Assert.AreEqual(expected.y, path[0][0].y, 1e-9);
        }

        [Test]
        public void LastPiece_OnlyWhenOneLooseAndNotHeld()
        {
            var t = Table(Case("v04-classico-48"));
            Assert.IsNull(TableLocator.LastPiece(t));
            var loose = t.Pieces.ToList();
            var last = loose[loose.Count - 1];
            foreach (var p in loose)
                if (p != last)
                    t.PlaceDirect(p);
            Assert.AreSame(last, TableLocator.LastPiece(t));
            t.Grab(last, last.Position);
            Assert.IsNull(TableLocator.LastPiece(t));
        }

        [Test]
        public void Locate_PlacedOrNull_DoesNothing()
        {
            var t = Table(Case("v04-classico-48"));
            var placed = t.Pieces.First(p => !p.Placed && t.CanPlace(p));
            t.PlaceDirect(placed);
            t.Locator.Locate(placed);
            t.Locator.Locate(null);
            Assert.IsNull(t.Locator.Piece);
            Assert.AreEqual(0, t.Locator.Step);
        }
    }
}
