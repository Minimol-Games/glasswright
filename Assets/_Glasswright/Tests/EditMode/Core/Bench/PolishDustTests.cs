using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D07 · o pó de giz do polimento (HTML: gwPoPrepara, estampa, escovar, cantos), contra o golden bench-polish.json:
    /// o gwPoPrepara real sobre a mesa real com os pontos da solda, e o pano real por roteiros. Nas mesas com as
    /// máscaras do canvas (chumbo, fora da silhueta e o blur), a conta do pó parte delas e tem de bater exata; nas
    /// outras, o Core faz o próprio raster e o pó bate dentro da tolerância do antisserrilhado e do blur.
    /// </summary>
    public sealed class PolishDustTests
    {
        private const double Exact = 1e-9;

        private static JArray Tables => (JArray)Golden.File("bench-polish")["tables"]!;

        private static JObject Table(string name) => (JObject)Tables.First(t => (string)t["name"] == name);

        public static IEnumerable<TestCaseData> MaskCases() =>
            Tables.Where(t => t["masks"] != null).Select(t => (string)t["name"]).Select(n => new TestCaseData(n));

        public static IEnumerable<TestCaseData> AllCases() =>
            Tables.Select(t => new TestCaseData((string)t["name"]));

        private static List<PolishPoint> Points(JObject t) =>
            ((JArray)t["points"]!).Select(p => new PolishPoint(new double2((double)p[0]!, (double)p[1]!), (bool)p[2]!,
                (bool)p[3]!, (double)p[4]!)).ToList();

        private static bool[] Rle(string text, int length)
        {
            var mask = new bool[length];
            var i = 0;
            foreach (var part in text.Split(','))
            {
                var kv = part.Split(':');
                var on = kv[0] == "1";
                var n = int.Parse(kv[1]);
                for (var k = 0; k < n; k++) mask[i++] = on;
            }
            Assert.AreEqual(length, i, "tamanho da máscara");
            return mask;
        }

        private static PolishDust FromMasks(JObject t)
        {
            var raster = (JArray)t["raster"]!;
            var n = (int)raster[0]! * (int)raster[1]!;
            var masks = (JObject)t["masks"]!;
            return PolishDust.FromMasks(HtmlWindows.Get((string)t["window"]), CutKinds.FromHtmlId((string)t["cut"]),
                Points(t), Rle((string)masks["lead"]!, n), Rle((string)masks["outside"]!, n),
                Convert.FromBase64String((string)masks["blur"]!));
        }

        private static PolishDust Rasterized(JObject t) =>
            new PolishDust(HtmlWindows.Get((string)t["window"]), CutKinds.FromHtmlId((string)t["cut"]), Points(t));

        [TestCaseSource(nameof(AllCases))]
        public void Grid_MatchesHtml(string name)
        {
            var t = Table(name);
            var dust = Rasterized(t);

            Assert.AreEqual((double)t["width"]!, dust.Width, 1e-9, "largura");
            Assert.AreEqual((double)t["height"]!, dust.Height, 1e-9, "altura");
            Assert.AreEqual((int)t["raster"]![0]!, dust.RasterWidth, "gw");
            Assert.AreEqual((int)t["raster"]![1]!, dust.RasterHeight, "gh");
            Assert.AreEqual((int)t["grid"]![0]!, dust.Columns, "colunas");
            Assert.AreEqual((int)t["grid"]![1]!, dust.Rows, "linhas");
        }

        [TestCaseSource(nameof(MaskCases))]
        public void Cells_FromHtmlMasks_MatchExactly(string name)
        {
            var t = Table(name);
            var dust = FromMasks(t);
            var cells = (JObject)t["cells"]!;

            for (var layer = 0; layer < 3; layer++)
            {
                var expected = (JArray)cells[new[] { "a", "b", "c" }[layer]]!;
                for (var i = 0; i < expected.Count; i++)
                    Assert.AreEqual((double)expected[i]!, dust.InitialDust(layer, i), Exact, $"camada {layer} célula {i}");
            }
            var edge = (JArray)cells["edge"]!;
            var count = (JArray)cells["count"]!;
            for (var i = 0; i < edge.Count; i++)
            {
                Assert.AreEqual((double)edge[i]!, dust.EdgeWeight(i), Exact, $"borda {i}");
                Assert.AreEqual((double)count[i]!, dust.PixelCount(i), Exact, $"pixels {i}");
            }
            Assert.AreEqual((double)t["total"]!, dust.Total, Exact, "S0");
            Assert.AreEqual((double)t["cornerTotal"]!, dust.CornerTotal, Exact, "cantoS0");
            CollectionAssert.AreEqual(((JArray)t["corners"]!).Select(x => (int)x!).ToArray(), dust.CornerCells.ToArray(),
                "células dos cantos");
        }

        private static void AssertStrokes(JObject t, PolishDust dust, double progressTol, double cleanTol, bool exact)
        {
            foreach (var st in (JArray)t["strokes"]!)
            {
                var name = (string)st["name"]!;
                dust.Reset();
                var calls = ((JArray)st["calls"]!).ToDictionary(k => (int)k[0]!);
                var path = PathOf(t, name);
                double2? last = null;
                var dustCount = 0;
                for (var i = 0; i < path.Count; i++)
                {
                    var p = path[i];
                    if (calls.TryGetValue(i, out var call))
                    {
                        Assert.AreEqual((double)call[1]!, p.x, 1e-6, $"{name} {i} x");
                        Assert.AreEqual((double)call[2]!, p.y, 1e-6, $"{name} {i} y");
                    }
                    var r = dust.Brush(last ?? p, p, false);
                    last = p;
                    if (r.Dust) dustCount++;
                    if (call == null) continue;
                    Assert.AreEqual((double)call[3]!, r.Progress, progressTol, $"{name} {i} progresso");
                    Assert.AreEqual((double)call[4]!, r.Clean, cleanTol, $"{name} {i} limpo");
                }
                if (!exact) continue;
                Assert.AreEqual((int)st["dust"]!, dustCount, $"{name} poeira");
                Assert.AreEqual((bool)st["corners"]!, dust.CornersClean, $"{name} cantos");
                Assert.AreEqual((double)st["cornersLeft"]!, dust.CornersLeft, 1e-7, $"{name} cantos restantes");
                // A sobra soma milhares de células: os pontos arredondados mudam a última casa de cada float, então a
                // tolerância é relativa (1e-8 da soma).
                for (var layer = 0; layer < 3; layer++)
                {
                    var left = (double)st["left"]![layer]!;
                    Assert.AreEqual(left, dust.Left(layer), left * 1e-8, $"{name} sobra {layer}");
                }
            }
        }

        // O caminho do traço vem do golden quando ele guarda todas as chamadas; o ziguezague guarda uma a cada 8,
        // então é refeito como no extrator (linhas a cada 46 px, passos de até 18 px, ida e volta).
        private static List<double2> PathOf(JObject t, string name)
        {
            double w = (double)t["width"]!, h = (double)t["height"]!;
            if (name != "ziguezague")
                return ((JArray)t["strokes"]!.First(s => (string)s["name"] == name)["calls"]!)
                    .Select(k => new double2((double)k[1]!, (double)k[2]!)).ToList();
            var path = new List<double2>();
            var n = (int)math.max(1, math.ceil(w / 18));
            var k2 = 0;
            for (double y = 20; y < h; y += 46, k2++)
                for (var k = 0; k <= n; k++)
                {
                    var x = w * k / n;
                    path.Add(new double2(k2 % 2 == 1 ? w - x : x, y));
                }
            return path;
        }

        [TestCaseSource(nameof(MaskCases))]
        public void Brush_FromHtmlMasks_MatchesExactly(string name)
        {
            // Os pontos do traço saem do golden arredondados a 1e-6 px: o pó que sobra numa célula muda na última casa do
            // float, e o progresso e o limpo ficam a até 1e-7 do HTML.
            var t = Table(name);
            AssertStrokes(t, FromMasks(t), 1e-7, 1e-7, true);
        }

        [TestCaseSource(nameof(AllCases))]
        public void Brush_OwnRaster_MatchesHtmlWithinRaster(string name)
        {
            // O raster do Core não é o antisserrilhado nem o blur do Skia: o pó total muda menos de 1,5% e o progresso
            // de cada passada menos de ,015. O limpo olha uma célula só (o som do pano) e muda até ,12.
            var t = Table(name);
            var dust = Rasterized(t);
            Assert.AreEqual((double)t["total"]!, dust.Total, (double)t["total"]! * .015, "S0");
            AssertStrokes(t, dust, .015, .12, false);
        }

        [TestCaseSource(nameof(MaskCases))]
        public void Raster_MatchesHtmlMasksWithinAntialiasing(string name)
        {
            var t = Table(name);
            var n = (int)t["raster"]![0]! * (int)t["raster"]![1]!;
            var masks = (JObject)t["masks"]!;
            var lead = Rle((string)masks["lead"]!, n);
            var outside = Rle((string)masks["outside"]!, n);
            var blur = Convert.FromBase64String((string)masks["blur"]!);
            var r = PolishDust.Rasterize(HtmlWindows.Get((string)t["window"]));

            int leadOn = lead.Count(x => x), leadDiff = 0, outsideDiff = 0, blurWorst = 0;
            for (var i = 0; i < n; i++)
            {
                if (lead[i] != r.Lead[i]) leadDiff++;
                if (outside[i] != r.Outside[i]) outsideDiff++;
                blurWorst = math.max(blurWorst, math.abs(blur[i] - r.Blur[i]));
            }
            Assert.LessOrEqual(leadDiff, leadOn * .04, "chumbo");
            Assert.LessOrEqual(outsideDiff, (int)t["raster"]![0]! + (int)t["raster"]![1]!, "fora da silhueta");
            Assert.LessOrEqual(blurWorst, 6, "blur");
        }

        [Test]
        public void Brush_SamePoint_StampsOnce()
        {
            // HTML: escovar(a, b) com a = b (o pointerdown) faz n = max(1, ceil(0/12)) = 1 estampa.
            var dust = Rasterized(Table("v04-classico-48"));
            var r = dust.Brush(new double2(200, 300), new double2(200, 300), false);
            Assert.AreEqual(1, r.Stamps.Count);
            Assert.AreEqual(new double2(200, 300), r.Stamps[0]);
        }

        [Test]
        public void Brush_LongMove_StampsEvery12Px()
        {
            // HTML: n = ceil(d/12), estampas em k/n para k = 1…n (o ponto de saída não é estampado de novo).
            var dust = Rasterized(Table("v04-classico-48"));
            var r = dust.Brush(new double2(100, 300), new double2(150, 300), false);
            Assert.AreEqual(5, r.Stamps.Count);
            Assert.AreEqual(110, r.Stamps[0].x, 1e-9);
            Assert.AreEqual(150, r.Stamps[4].x, 1e-9);
        }

        [Test]
        public void Brush_LowPower_NoDust()
        {
            // HTML: ftx_poeira só sem o baixo consumo.
            var dust = Rasterized(Table("v04-classico-48"));
            var r = dust.Brush(new double2(100, 300), new double2(200, 300), true);
            Assert.IsFalse(r.Dust);
        }
    }
}
